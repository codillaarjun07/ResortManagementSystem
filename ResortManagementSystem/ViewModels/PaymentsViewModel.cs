using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class PaymentsViewModel : ObservableObject
{
    private readonly PaymentRepository _paymentRepository = new();
    private List<Payment> _allPayments = [];

    public ObservableCollection<Payment> Payments { get; } = [];
    public ObservableCollection<ReservationPaymentOption> Reservations { get; } = [];
    public ObservableCollection<string> PaymentMethodFilters { get; } = ["All", "Cash", "GCash", "Card", "Bank Transfer"];
    public ObservableCollection<string> PaymentMethods { get; } = ["Cash", "GCash", "Card", "Bank Transfer"];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string selectedPaymentMethodFilter = "All";

    [ObservableProperty]
    private Payment? selectedPayment;

    [ObservableProperty]
    private ReservationPaymentOption? selectedReservation;

    [ObservableProperty]
    private bool isPaymentFormOpen;

    [ObservableProperty]
    private bool isDeleteConfirmationOpen;

    [ObservableProperty]
    private bool isEditing;

    [ObservableProperty]
    private string formTitle = "Add Payment";

    [ObservableProperty]
    private decimal amount;

    [ObservableProperty]
    private DateTime paymentDate = DateTime.Today;

    [ObservableProperty]
    private string paymentMethod = "Cash";

    [ObservableProperty]
    private string referenceNumber = string.Empty;

    [ObservableProperty]
    private string notes = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public PaymentsViewModel()
    {
        LoadReservations();
        LoadPayments();
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedPaymentMethodFilterChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedReservationChanged(ReservationPaymentOption? value)
    {
        if (!IsEditing && value is not null)
        {
            Amount = value.TotalAmount;
        }
    }

    [RelayCommand]
    private void AddPayment()
    {
        ClearForm();
        IsEditing = false;
        FormTitle = "Add Payment";
        IsPaymentFormOpen = true;
    }

    [RelayCommand]
    private void EditPayment(Payment? payment)
    {
        if (payment is null)
        {
            return;
        }

        SelectedPayment = payment;
        SelectedReservation = Reservations.FirstOrDefault(reservation => reservation.ReservationId == payment.ReservationId);
        Amount = payment.Amount;
        PaymentDate = payment.PaymentDate;
        PaymentMethod = payment.PaymentMethod;
        ReferenceNumber = payment.ReferenceNumber;
        Notes = payment.Notes;
        ErrorMessage = string.Empty;
        IsEditing = true;
        FormTitle = "Edit Payment";
        IsPaymentFormOpen = true;
    }

    [RelayCommand]
    private void DeletePayment(Payment? payment)
    {
        if (payment is null)
        {
            return;
        }

        SelectedPayment = payment;
        IsDeleteConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (SelectedPayment is null)
        {
            return;
        }

        _paymentRepository.DeletePayment(SelectedPayment.Id);
        IsDeleteConfirmationOpen = false;
        SelectedPayment = null;
        LoadPayments();
    }

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = string.Empty;

        if (SelectedReservation is null || SelectedReservation.ReservationId <= 0)
        {
            ErrorMessage = "Reservation is required.";
            return;
        }

        if (Amount <= 0)
        {
            ErrorMessage = "Amount must be greater than zero.";
            return;
        }

        if (string.IsNullOrWhiteSpace(PaymentMethod))
        {
            ErrorMessage = "Payment method is required.";
            return;
        }

        if (PaymentDate == default)
        {
            ErrorMessage = "Payment date is required.";
            return;
        }

        Payment payment = new()
        {
            Id = SelectedPayment?.Id ?? 0,
            ReservationId = SelectedReservation.ReservationId,
            Amount = Amount,
            PaymentDate = PaymentDate.Date,
            PaymentMethod = PaymentMethod,
            ReferenceNumber = ReferenceNumber,
            Notes = Notes
        };

        if (IsEditing)
        {
            _paymentRepository.UpdatePayment(payment);
        }
        else
        {
            _paymentRepository.AddPayment(payment);
        }

        IsPaymentFormOpen = false;
        LoadPayments();
    }

    [RelayCommand]
    private void Cancel()
    {
        IsPaymentFormOpen = false;
        IsDeleteConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    private void LoadReservations()
    {
        Reservations.Clear();
        foreach (ReservationPaymentOption reservation in _paymentRepository.GetReservationsForDropdown())
        {
            Reservations.Add(reservation);
        }
    }

    private void LoadPayments()
    {
        _allPayments = _paymentRepository.GetAllPayments();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string search = SearchText.Trim();
        IEnumerable<Payment> filteredPayments = _allPayments;

        if (!string.IsNullOrWhiteSpace(search))
        {
            filteredPayments = filteredPayments.Where(payment =>
                payment.GuestName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                payment.RoomNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                payment.PaymentMethod.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                payment.ReferenceNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                payment.Notes.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedPaymentMethodFilter != "All")
        {
            filteredPayments = filteredPayments.Where(payment => payment.PaymentMethod == SelectedPaymentMethodFilter);
        }

        Payments.Clear();
        foreach (Payment payment in filteredPayments)
        {
            Payments.Add(payment);
        }
    }

    private void ClearForm()
    {
        SelectedPayment = null;
        SelectedReservation = Reservations.FirstOrDefault();
        Amount = SelectedReservation?.TotalAmount ?? 0;
        PaymentDate = DateTime.Today;
        PaymentMethod = "Cash";
        ReferenceNumber = string.Empty;
        Notes = string.Empty;
        ErrorMessage = string.Empty;
    }
}
