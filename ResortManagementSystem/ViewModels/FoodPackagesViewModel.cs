using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ResortManagementSystem.Models;
using ResortManagementSystem.Services;

namespace ResortManagementSystem.ViewModels;

public partial class FoodPackagesViewModel : ObservableObject
{
    private readonly FoodPackageRepository _foodPackageRepository = new();
    private readonly FoodOrderRepository _foodOrderRepository = new();
    private readonly GuestRepository _guestRepository = new();

    public ObservableCollection<FoodPackage> FoodPackages { get; } = [];
    public ObservableCollection<FoodCartItem> CartItems { get; } = [];
    public ObservableCollection<FoodOrder> FoodOrders { get; } = [];
    public ObservableCollection<FoodOrderItem> SelectedOrderItems { get; } = [];
    public ObservableCollection<Guest> Guests { get; } = [];
    public ObservableCollection<string> StatusFilters { get; } = ["All", "Active", "Inactive"];
    public ObservableCollection<string> PaymentMethods { get; } = ["Cash", "Gcash", "Card", "Bank Transfer"];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string selectedStatusFilter = "All";

    [ObservableProperty]
    private string cartMessage = "No food packages selected yet.";

    [ObservableProperty]
    private int cartItemCount;

    [ObservableProperty]
    private string cartTotal = "P0.00";

    [ObservableProperty]
    private decimal cartTotalAmount;

    [ObservableProperty]
    private FoodPackage? selectedPackage;

    [ObservableProperty]
    private FoodOrder? selectedOrder;

    [ObservableProperty]
    private Guest? selectedGuest;

    [ObservableProperty]
    private bool isPackageFormOpen;

    [ObservableProperty]
    private bool isDeletePackageConfirmationOpen;

    [ObservableProperty]
    private bool isCheckoutOpen;

    [ObservableProperty]
    private bool isOrderDetailsOpen;

    [ObservableProperty]
    private bool isPaymentOpen;

    [ObservableProperty]
    private bool isDeleteOrderConfirmationOpen;

    [ObservableProperty]
    private bool isEditingPackage;

    [ObservableProperty]
    private string packageFormTitle = "Add Food Package";

    [ObservableProperty]
    private string packageName = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private decimal price;

    [ObservableProperty]
    private string includedItems = string.Empty;

    [ObservableProperty]
    private int goodForGuests = 1;

    [ObservableProperty]
    private bool isActive = true;

    [ObservableProperty]
    private string orderNotes = string.Empty;

    [ObservableProperty]
    private decimal paymentAmount;

    [ObservableProperty]
    private string paymentMethod = "Cash";

    [ObservableProperty]
    private string paymentReferenceNumber = string.Empty;

    [ObservableProperty]
    private string paymentNotes = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public FoodPackagesViewModel()
    {
        LoadFoodPackages();
        LoadCart();
        LoadGuests();
        LoadFoodOrders();
    }

    partial void OnSearchTextChanged(string value)
    {
        LoadFoodPackages();
    }

    partial void OnSelectedStatusFilterChanged(string value)
    {
        LoadFoodPackages();
    }

    [RelayCommand]
    private void AddFoodPackage()
    {
        ClearPackageForm();
        PackageFormTitle = "Add Food Package";
        IsEditingPackage = false;
        IsPackageFormOpen = true;
    }

    [RelayCommand]
    private void EditFoodPackage(FoodPackage? foodPackage)
    {
        if (foodPackage is null)
        {
            return;
        }

        SelectedPackage = foodPackage;
        PackageName = foodPackage.PackageName;
        Description = foodPackage.Description;
        Price = foodPackage.Price;
        IncludedItems = foodPackage.IncludedItems;
        GoodForGuests = foodPackage.GoodForGuests;
        IsActive = foodPackage.IsActive;
        PackageFormTitle = "Edit Food Package";
        IsEditingPackage = true;
        ErrorMessage = string.Empty;
        IsPackageFormOpen = true;
    }

    [RelayCommand]
    private void SavePackage()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(PackageName))
        {
            ErrorMessage = "Package name is required.";
            return;
        }

        if (Price <= 0)
        {
            ErrorMessage = "Price must be greater than zero.";
            return;
        }

        if (GoodForGuests <= 0)
        {
            ErrorMessage = "Good for guests must be greater than zero.";
            return;
        }

        FoodPackage foodPackage = new()
        {
            Id = SelectedPackage?.Id ?? 0,
            PackageName = PackageName,
            Description = Description,
            Price = Price,
            IncludedItems = IncludedItems,
            GoodForGuests = GoodForGuests,
            IsActive = IsActive
        };

        if (IsEditingPackage)
        {
            _foodPackageRepository.UpdateFoodPackage(foodPackage);
        }
        else
        {
            _foodPackageRepository.AddFoodPackage(foodPackage);
        }

        IsPackageFormOpen = false;
        LoadFoodPackages();
    }

    [RelayCommand]
    private void DeleteFoodPackage(FoodPackage? foodPackage)
    {
        if (foodPackage is null)
        {
            return;
        }

        SelectedPackage = foodPackage;
        IsDeletePackageConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDeletePackage()
    {
        if (SelectedPackage is null)
        {
            return;
        }

        _foodPackageRepository.DeleteFoodPackage(SelectedPackage.Id);
        IsDeletePackageConfirmationOpen = false;
        SelectedPackage = null;
        LoadFoodPackages();
        LoadCart();
    }

    [RelayCommand]
    private void AddToCart(FoodPackage? foodPackage)
    {
        if (foodPackage is null || !foodPackage.IsActive)
        {
            return;
        }

        _foodOrderRepository.AddToCart(foodPackage);
        CartMessage = $"{foodPackage.PackageName} added to cart.";
        LoadCart();
    }

    [RelayCommand]
    private void IncreaseQuantity(FoodCartItem? item)
    {
        if (item is null)
        {
            return;
        }

        _foodOrderRepository.UpdateCartQuantity(item.Id, item.Quantity + 1);
        LoadCart();
    }

    [RelayCommand]
    private void DecreaseQuantity(FoodCartItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (item.Quantity <= 1)
        {
            _foodOrderRepository.RemoveCartItem(item.Id);
        }
        else
        {
            _foodOrderRepository.UpdateCartQuantity(item.Id, item.Quantity - 1);
        }

        LoadCart();
    }

    [RelayCommand]
    private void RemoveCartItem(FoodCartItem? item)
    {
        if (item is null)
        {
            return;
        }

        _foodOrderRepository.RemoveCartItem(item.Id);
        LoadCart();
    }

    [RelayCommand]
    private void Checkout()
    {
        ErrorMessage = string.Empty;

        if (CartItems.Count == 0)
        {
            ErrorMessage = "Add at least one food package before checkout.";
            return;
        }

        SelectedGuest = Guests.FirstOrDefault();
        OrderNotes = string.Empty;
        IsCheckoutOpen = true;
    }

    [RelayCommand]
    private void ConfirmOrder()
    {
        ErrorMessage = string.Empty;

        if (SelectedGuest is null)
        {
            ErrorMessage = "Select the guest who bought this food order.";
            return;
        }

        List<FoodCartItem> cartItems = CartItems.ToList();
        _foodOrderRepository.CreateOrder(SelectedGuest.Id, SelectedGuest.FullName, OrderNotes, cartItems);
        IsCheckoutOpen = false;
        CartMessage = "Order confirmed. Cart cleared.";
        LoadCart();
        LoadFoodOrders();
    }

    [RelayCommand]
    private void ViewOrderDetails(FoodOrder? order)
    {
        if (order is null)
        {
            return;
        }

        SelectedOrder = order;
        LoadSelectedOrderItems(order.Id);
        IsOrderDetailsOpen = true;
    }

    [RelayCommand]
    private void MarkAsReceived(FoodOrder? order)
    {
        if (order is null)
        {
            return;
        }

        _foodOrderRepository.UpdateOrderStatus(order.Id, "Received");
        LoadFoodOrders();
    }

    [RelayCommand]
    private void CancelOrder(FoodOrder? order)
    {
        if (order is null)
        {
            return;
        }

        _foodOrderRepository.UpdateOrderStatus(order.Id, "Cancelled");
        LoadFoodOrders();
    }

    [RelayCommand]
    private void DeleteOrder(FoodOrder? order)
    {
        if (order is null)
        {
            return;
        }

        SelectedOrder = order;
        IsDeleteOrderConfirmationOpen = true;
    }

    [RelayCommand]
    private void ConfirmDeleteOrder()
    {
        if (SelectedOrder is null)
        {
            return;
        }

        _foodOrderRepository.DeleteOrder(SelectedOrder.Id);
        IsDeleteOrderConfirmationOpen = false;
        SelectedOrder = null;
        LoadFoodOrders();
    }

    [RelayCommand]
    private void AddPayment(FoodOrder? order)
    {
        if (order is null)
        {
            return;
        }

        SelectedOrder = order;
        PaymentAmount = order.PaymentStatus == "Paid" ? 0 : order.TotalAmount;
        PaymentMethod = "Cash";
        PaymentReferenceNumber = string.Empty;
        PaymentNotes = string.Empty;
        ErrorMessage = string.Empty;
        IsPaymentOpen = true;
    }

    [RelayCommand]
    private void SavePayment()
    {
        ErrorMessage = string.Empty;

        if (SelectedOrder is null)
        {
            return;
        }

        if (PaymentAmount <= 0)
        {
            ErrorMessage = "Payment amount must be greater than zero.";
            return;
        }

        if (string.IsNullOrWhiteSpace(PaymentMethod))
        {
            ErrorMessage = "Payment method is required.";
            return;
        }

        _foodOrderRepository.AddPayment(new FoodPayment
        {
            FoodOrderId = SelectedOrder.Id,
            GuestName = SelectedOrder.GuestName,
            Amount = PaymentAmount,
            PaymentDate = DateTime.Today,
            PaymentMethod = PaymentMethod,
            ReferenceNumber = PaymentReferenceNumber,
            Notes = PaymentNotes
        });

        IsPaymentOpen = false;
        LoadFoodOrders();
    }

    [RelayCommand]
    private void CloseModal()
    {
        IsPackageFormOpen = false;
        IsDeletePackageConfirmationOpen = false;
        IsCheckoutOpen = false;
        IsOrderDetailsOpen = false;
        IsPaymentOpen = false;
        IsDeleteOrderConfirmationOpen = false;
        ErrorMessage = string.Empty;
    }

    private void LoadFoodPackages()
    {
        FoodPackages.Clear();

        foreach (FoodPackage foodPackage in _foodPackageRepository.GetAllFoodPackages(SearchText, SelectedStatusFilter))
        {
            FoodPackages.Add(foodPackage);
        }
    }

    private void LoadCart()
    {
        CartItems.Clear();

        foreach (FoodCartItem item in _foodOrderRepository.GetCartItems())
        {
            CartItems.Add(item);
        }

        CartItemCount = CartItems.Sum(item => item.Quantity);
        CartTotalAmount = CartItems.Sum(item => item.Subtotal);
        CartTotal = $"P{CartTotalAmount:N2}";
        CartMessage = CartItems.Count == 0 ? "No food packages selected yet." : "Cart saved in SQLite.";
    }

    private void LoadGuests()
    {
        Guests.Clear();

        foreach (Guest guest in _guestRepository.GetAllGuest())
        {
            Guests.Add(guest);
        }
    }

    private void LoadFoodOrders()
    {
        FoodOrders.Clear();

        foreach (FoodOrder order in _foodOrderRepository.GetFoodOrders())
        {
            FoodOrders.Add(order);
        }
    }

    private void LoadSelectedOrderItems(int foodOrderId)
    {
        SelectedOrderItems.Clear();

        foreach (FoodOrderItem item in _foodOrderRepository.GetOrderItems(foodOrderId))
        {
            SelectedOrderItems.Add(item);
        }
    }

    private void ClearPackageForm()
    {
        SelectedPackage = null;
        PackageName = string.Empty;
        Description = string.Empty;
        Price = 0;
        IncludedItems = string.Empty;
        GoodForGuests = 1;
        IsActive = true;
        ErrorMessage = string.Empty;
    }
}
