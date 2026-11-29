using System;

namespace Norbit.Tasks.UnitTesting
{
    #region Модели данных

    /// <summary>
    /// Статус бронирования.
    /// </summary>
    public enum BookingStatus
    {
        Confirmed,
        PaymentFailed
    }

    /// <summary>
    /// Запрос на создание бронирования.
    /// </summary>
    public sealed record BookingRequest(
        int EventId,
        string CustomerEmail,
        int SeatsCount,
        decimal PricePerSeat);

    /// <summary>
    /// Информация о созданном бронировании.
    /// </summary>
    public sealed record Booking(
        Guid Id,
        int EventId,
        string CustomerEmail,
        int SeatsCount,
        decimal TotalAmount,
        DateTimeOffset CreatedAt,
        BookingStatus Status);

    #endregion

    #region Интерфейсы зависимостей

    /// <summary>
    /// Репозиторий мероприятий.
    /// </summary>
    public interface IEventRepository
    {
        bool Exists(int eventId);
        int GetAvailableSeats(int eventId);
        void ReserveSeats(int eventId, int seatsCount);
        void ReleaseSeats(int eventId, int seatsCount);
    }

    /// <summary>
    /// Репозиторий бронирований.
    /// </summary>
    public interface IBookingRepository
    {
        void Save(Booking booking);
    }

    /// <summary>
    /// Сервис проведения платежей.
    /// </summary>
    public interface IPaymentService
    {
        bool Charge(string customerEmail, decimal amount);
    }

    /// <summary>
    /// Поставщик системного времени.
    /// </summary>
    public interface IClock
    {
        DateTimeOffset UtcNow { get; }
    }

    /// <summary>
    /// Генератор уникальных идентификаторов бронирования.
    /// </summary>
    public interface IBookingIdGenerator
    {
        Guid Create();
    }

    #endregion

    #region Сервис бронирования

    /// <summary>
    /// Сервис создания и обработки бронирований билетов.
    /// </summary>
    public sealed class BookingService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly IPaymentService _paymentService;
        private readonly IClock _clock;
        private readonly IBookingIdGenerator _idGenerator;

        /// <summary>
        /// Инициализирует сервис бронирования всеми необходимыми зависимостями.
        /// </summary>
        public BookingService(
            IEventRepository eventRepository,
            IBookingRepository bookingRepository,
            IPaymentService paymentService,
            IClock clock,
            IBookingIdGenerator idGenerator)
        {
            _eventRepository = eventRepository ?? throw new ArgumentNullException(nameof(eventRepository));
            _bookingRepository = bookingRepository ?? throw new ArgumentNullException(nameof(bookingRepository));
            _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _idGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
        }

        /// <summary>
        /// Выполняет валидацию, резервирование мест, оплату и сохранение бронирования.
        /// </summary>
        /// <param name="request">Данные запроса на бронирование.</param>
        /// <returns>Созданный объект бронирования со статусом оплаты.</returns>
        public Booking CreateBooking(BookingRequest request)
        {
            #region Валидация входных данных

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request), "Запрос на бронирование не может быть null.");
            }

            if (request.EventId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(request.EventId), "Идентификатор мероприятия должен быть положительным.");
            }

            if (string.IsNullOrWhiteSpace(request.CustomerEmail) || !request.CustomerEmail.Contains("@"))
            {
                throw new ArgumentException("Email клиента некорректен или пуст.", nameof(request.CustomerEmail));
            }

            if (request.SeatsCount < 1 || request.SeatsCount > 10)
            {
                throw new ArgumentOutOfRangeException(nameof(request.SeatsCount), "Количество мест должно быть от 1 до 10.");
            }

            if (request.PricePerSeat <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(request.PricePerSeat), "Цена за место должна быть больше 0.");
            }

            #endregion

            #region Проверка доступности мероприятия и мест

            if (!_eventRepository.Exists(request.EventId))
            {
                throw new InvalidOperationException($"Мероприятие с ID {request.EventId} не найдено.");
            }

            int availableSeats = _eventRepository.GetAvailableSeats(request.EventId);
            if (availableSeats < request.SeatsCount)
            {
                throw new InvalidOperationException($"Недостаточно свободных мест на мероприятии. Доступно: {availableSeats}.");
            }

            #endregion

            decimal totalAmount = request.SeatsCount * request.PricePerSeat;
            Guid bookingId = _idGenerator.Create();
            DateTimeOffset createdAt = _clock.UtcNow;

            // 1. Резервируем места
            _eventRepository.ReserveSeats(request.EventId, request.SeatsCount);

            // 2. Пытаемся списать оплату
            bool paymentSuccess;
            try
            {
                paymentSuccess = _paymentService.Charge(request.CustomerEmail, totalAmount);
            }
            catch
            {
                // При ошибке сервиса оплаты обязательно освобождаем зарезервированные места и прокидываем ошибку дальше
                _eventRepository.ReleaseSeats(request.EventId, request.SeatsCount);
                throw;
            }

            // 3. Обработка результата оплаты
            if (paymentSuccess)
            {
                var booking = new Booking(
                    bookingId,
                    request.EventId,
                    request.CustomerEmail,
                    request.SeatsCount,
                    totalAmount,
                    createdAt,
                    BookingStatus.Confirmed);

                _bookingRepository.Save(booking);
                return booking;
            }
            else
            {
                // Оплата отклонена: освобождаем места и фиксируем статус PaymentFailed
                _eventRepository.ReleaseSeats(request.EventId, request.SeatsCount);

                var failedBooking = new Booking(
                    bookingId,
                    request.EventId,
                    request.CustomerEmail,
                    request.SeatsCount,
                    totalAmount,
                    createdAt,
                    BookingStatus.PaymentFailed);

                _bookingRepository.Save(failedBooking);
                return failedBooking;
            }
        }
    }

    #endregion
}
