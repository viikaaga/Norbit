using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Norbit.Tasks.UnitTesting.Tests
{
    #region Fake-классы для изоляции тестов

    public sealed class FakeEventRepository : IEventRepository
    {
        public bool EventExists { get; set; } = true;
        public int AvailableSeats { get; set; } = 100;
        public int ReserveCallsCount { get; private set; }
        public int ReleaseCallsCount { get; private set; }

        public bool Exists(int eventId) => EventExists;

        public int GetAvailableSeats(int eventId) => AvailableSeats;

        public void ReserveSeats(int eventId, int seatsCount)
        {
            ReserveCallsCount++;
        }

        public void ReleaseSeats(int eventId, int seatsCount)
        {
            ReleaseCallsCount++;
        }
    }

    public sealed class FakeBookingRepository : IBookingRepository
    {
        public Booking SavedBooking { get; private set; }
        public int SaveCallsCount { get; private set; }

        public void Save(Booking booking)
        {
            SavedBooking = booking;
            SaveCallsCount++;
        }
    }

    public sealed class FakePaymentService : IPaymentService
    {
        public bool PaymentResult { get; set; } = true;
        public Exception ExceptionToThrow { get; set; }
        public int ChargeCallsCount { get; private set; }
        public decimal LastChargedAmount { get; private set; }
        public string LastCustomerEmail { get; private set; }

        public bool Charge(string customerEmail, decimal amount)
        {
            ChargeCallsCount++;
            LastCustomerEmail = customerEmail;
            LastChargedAmount = amount;

            if (ExceptionToThrow != null)
            {
                throw ExceptionToThrow;
            }

            return PaymentResult;
        }
    }

    public sealed class FakeClock : IClock
    {
        public DateTimeOffset CurrentTime { get; set; } = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

        public DateTimeOffset UtcNow => CurrentTime;
    }

    public sealed class FakeBookingIdGenerator : IBookingIdGenerator
    {
        public Guid FixedId { get; set; } = Guid.Parse("11111111-1111-1111-1111-111111111111");

        public Guid Create() => FixedId;
    }

    #endregion

    #region Тестовый класс

    /// <summary>
    /// Набор модульных тестов для проверки BookingService.
    /// </summary>
    [TestClass]
    public class BookingServiceTests
    {
        private FakeEventRepository _eventRepository;
        private FakeBookingRepository _bookingRepository;
        private FakePaymentService _paymentService;
        private FakeClock _clock;
        private FakeBookingIdGenerator _idGenerator;
        private BookingService _service;

        /// <summary>
        /// Подготовка чистых объектов перед каждым тестом.
        /// </summary>
        [TestInitialize]
        public void Setup()
        {
            _eventRepository = new FakeEventRepository();
            _bookingRepository = new FakeBookingRepository();
            _paymentService = new FakePaymentService();
            _clock = new FakeClock();
            _idGenerator = new FakeBookingIdGenerator();

            _service = new BookingService(
                _eventRepository,
                _bookingRepository,
                _paymentService,
                _clock,
                _idGenerator);
        }

        [TestMethod]
        public void CreateBooking_ValidRequestAndPaymentSuccess_ReturnsConfirmedBookingAndSaves()
        {
            // Arrange
            var request = new BookingRequest(1, "client@test.com", 2, 1500m);

            // Act
            Booking result = _service.CreateBooking(request);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_idGenerator.FixedId, result.Id);
            Assert.AreEqual(_clock.CurrentTime, result.CreatedAt);
            Assert.AreEqual(2, result.SeatsCount);
            Assert.AreEqual(3000m, result.TotalAmount);
            Assert.AreEqual(BookingStatus.Confirmed, result.Status);

            Assert.AreEqual(1, _eventRepository.ReserveCallsCount);
            Assert.AreEqual(0, _eventRepository.ReleaseCallsCount);
            Assert.AreEqual(1, _paymentService.ChargeCallsCount);
            Assert.AreEqual(3000m, _paymentService.LastChargedAmount);
            Assert.AreEqual(1, _bookingRepository.SaveCallsCount);
            Assert.AreEqual(result, _bookingRepository.SavedBooking);
        }

        [TestMethod]
        public void CreateBooking_PaymentFails_ReleasesSeatsAndReturnsPaymentFailedBooking()
        {
            // Arrange
            _paymentService.PaymentResult = false;
            var request = new BookingRequest(1, "client@test.com", 2, 1000m);

            // Act
            Booking result = _service.CreateBooking(request);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(BookingStatus.PaymentFailed, result.Status);
            Assert.AreEqual(1, _eventRepository.ReserveCallsCount);
            Assert.AreEqual(1, _eventRepository.ReleaseSeatsCount);
            Assert.AreEqual(1, _bookingRepository.SaveCallsCount);
            Assert.AreEqual(BookingStatus.PaymentFailed, _bookingRepository.SavedBooking.Status);
        }

        [TestMethod]
        public void CreateBooking_PaymentServiceThrows_ReleasesSeatsAndDoesNotSaveBooking()
        {
            // Arrange
            _paymentService.ExceptionToThrow = new InvalidOperationException("Ошибка шлюза");
            var request = new BookingRequest(1, "client@test.com", 2, 1000m);

            // Act & Assert
            Assert.ThrowsException<InvalidOperationException>(() => _service.CreateBooking(request));

            Assert.AreEqual(1, _eventRepository.ReserveCallsCount);
            Assert.AreEqual(1, _eventRepository.ReleaseSeatsCount);
            Assert.AreEqual(0, _bookingRepository.SaveCallsCount);
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        [DataRow(11)]
        [DataRow(100)]
        public void CreateBooking_InvalidSeatsCount_ThrowsArgumentOutOfRangeException(int seatsCount)
        {
            // Arrange
            var request = new BookingRequest(1, "client@test.com", seatsCount, 500m);

            // Act & Assert
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => _service.CreateBooking(request));

            Assert.AreEqual(0, _eventRepository.ReserveCallsCount);
            Assert.AreEqual(0, _paymentService.ChargeCallsCount);
            Assert.AreEqual(0, _bookingRepository.SaveCallsCount);
        }

        [TestMethod]
        public void CreateBooking_EventDoesNotExist_ThrowsInvalidOperationException()
        {
            // Arrange
            _eventRepository.EventExists = false;
            var request = new BookingRequest(999, "client@test.com", 2, 500m);

            // Act & Assert
            Assert.ThrowsException<InvalidOperationException>(() => _service.CreateBooking(request));

            Assert.AreEqual(0, _eventRepository.ReserveCallsCount);
            Assert.AreEqual(0, _paymentService.ChargeCallsCount);
            Assert.AreEqual(0, _bookingRepository.SaveCallsCount);
        }

        [TestMethod]
        public void CreateBooking_NotEnoughSeats_ThrowsInvalidOperationException()
        {
            // Arrange
            _eventRepository.AvailableSeats = 1;
            var request = new BookingRequest(1, "client@test.com", 3, 500m);

            // Act & Assert
            Assert.ThrowsException<InvalidOperationException>(() => _service.CreateBooking(request));

            Assert.AreEqual(0, _eventRepository.ReserveCallsCount);
            Assert.AreEqual(0, _paymentService.ChargeCallsCount);
            Assert.AreEqual(0, _bookingRepository.SaveCallsCount);
        }

        [DataTestMethod]
        [DataRow(1, 100, 100)]
        [DataRow(2, 500, 1000)]
        [DataRow(3, 1250, 3750)]
        public void CreateBooking_VariousSeatsAndPrices_CalculatesCorrectTotalAmount(int seats, double price, double expectedTotal)
        {
            // Arrange
            var request = new BookingRequest(1, "client@test.com", seats, (decimal)price);

            // Act
            Booking result = _service.CreateBooking(request);

            // Assert
            Assert.AreEqual((decimal)expectedTotal, result.TotalAmount);
        }
    }

    #endregion
}
