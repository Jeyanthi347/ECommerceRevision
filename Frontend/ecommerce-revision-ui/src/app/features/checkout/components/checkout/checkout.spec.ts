
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { CheckoutComponent } from './checkout';

import { CartService } from '../../../cart/services/cart';
import { CheckoutService } from '../../services/checkout';

import { Cart } from '../../../cart/models/cart.model';
import { Order } from '../../../orders/models/order.model';

describe('CheckoutComponent', () => {

  let component: CheckoutComponent;
  let fixture: ComponentFixture<CheckoutComponent>;

  const mockCartService = {
    getCart: vi.fn()
  };

  const mockCheckoutService = {
    createCheckoutRequest: vi.fn(),
    getCheckoutSummary: vi.fn(),
    placeOrder: vi.fn()
  };

  const mockCart: Cart = {
    cartId: 1,
    items: [
      {
        cartItemId: 1,
        productId: 1,
        productName: 'Laptop',
        sku: 'LAP001',
        unitPrice: 2500,
        quantity: 2,
        subTotal: 5000
      }
    ],
    totalItems: 2,
    totalAmount: 5000
  };

  const mockOrder: Order = {
    orderId: 1,
    orderDate: '2026-12-10T10:00:00',
    totalAmount: 5000,
    orderStatus: 'Pending',
    deliveryAddress: 'Dindigul, Tamil Nadu',
    paymentMethod: 'COD',
    paymentStatus: 'Pending',
    items: []
  };

  beforeEach(() => {

    vi.clearAllMocks();

    mockCartService.getCart.mockReturnValue(of(mockCart));

    mockCheckoutService.createCheckoutRequest.mockReturnValue({
      deliveryAddress:
        'Test Customer, 9876543210, 12 Main Street, Dindigul, Tamil Nadu, 624001',
      paymentMethod: 'COD'
    });

    mockCheckoutService.placeOrder.mockReturnValue(of(mockOrder));

    TestBed.configureTestingModule({
      imports: [CheckoutComponent],
      providers: [
        provideRouter([]),
        {
          provide: CartService,
          useValue: mockCartService
        },
        {
          provide: CheckoutService,
          useValue: mockCheckoutService
        }
      ]
    });

    fixture = TestBed.createComponent(CheckoutComponent);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // Fill the form with valid test data.
  function fillValidForm(): void {
    component.checkoutForm.patchValue({
      fullName: 'Test Customer',
      phoneNumber: '9876543210',
      city: 'Dindigul',
      state: 'Tamil Nadu',
      postalCode: '624001',
      paymentMethod: 'COD'
    });

    component.addressLines.at(0).setValue('12 Main Street');
  }

  // 1. Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // 2. Load cart when component initializes
  it('should load cart during initialization', () => {
    expect(mockCartService.getCart).toHaveBeenCalled();
    expect(component.cart).toEqual(mockCart);
  });

  // 3. Handle cart loading error
  it('should display an error when cart loading fails', () => {
    mockCartService.getCart.mockReturnValue(
      throwError(() => new Error('Cart loading failed'))
    );

    component.loadCart();

    expect(component.errorMessage).toBe(
      'Unable to load your cart. Please try again.'
    );

    expect(component.isLoading).toBe(false);
  });

  // 4. Calculate total items
  it('should return the total number of items', () => {
    expect(component.totalItems).toBe(2);
  });

  // 5. Calculate total amount
  it('should return the total cart amount', () => {
    expect(component.totalAmount).toBe(5000);
  });

  // 6. Add an address line
  it('should add a new address line', () => {
    component.addAddressLine();

    expect(component.addressLines.length).toBe(2);
  });

  // 7. Remove an address line
  it('should remove an address line', () => {
    component.addAddressLine();
    component.removeAddressLine(1);

    expect(component.addressLines.length).toBe(1);
  });

  // 8. Keep at least one address line
  it('should not remove the last address line', () => {
    component.removeAddressLine(0);

    expect(component.addressLines.length).toBe(1);
  });

  // 9. Do not submit an invalid form
  it('should not submit when the form is invalid', () => {
    component.checkout();

    expect(
      mockCheckoutService.placeOrder
    ).not.toHaveBeenCalled();

    expect(component.checkoutForm.touched).toBe(true);
  });

  // 10. Do not submit an empty cart
  it('should display an error when the cart is empty', () => {
    component.cart = {
      ...mockCart,
      items: [],
      totalItems: 0,
      totalAmount: 0
    };

    fillValidForm();
    component.checkout();

    expect(component.errorMessage).toBe(
      'Your cart is empty.'
    );

    expect(
      mockCheckoutService.placeOrder
    ).not.toHaveBeenCalled();
  });

  // 11. Successfully place an order
  it('should place an order successfully', () => {
    fillValidForm();

    component.checkout();

    expect(
      mockCheckoutService.createCheckoutRequest
    ).toHaveBeenCalled();

    expect(
      mockCheckoutService.placeOrder
    ).toHaveBeenCalled();

    expect(component.createdOrder).toEqual(mockOrder);

    expect(component.successMessage).toBe(
      'Your order has been placed successfully!'
    );

    expect(component.isSubmitting).toBe(false);
  });

  // 12. Handle checkout API error
  it('should display an error when checkout fails', () => {
    mockCheckoutService.placeOrder.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Unable to place order'
        }
      }))
    );

    fillValidForm();
    component.checkout();

    expect(component.errorMessage).toBe(
      'Unable to place order'
    );

    expect(component.isSubmitting).toBe(false);
  });

  // 13. Validate phone number
  it('should reject an invalid phone number', () => {
    fillValidForm();

    component.checkoutForm.controls.phoneNumber.setValue(
      '12345'
    );

    expect(
      component.checkoutForm.controls.phoneNumber.invalid
    ).toBe(true);
  });

  // 14. Validate postal code
  it('should reject an invalid postal code', () => {
    fillValidForm();

    component.checkoutForm.controls.postalCode.setValue(
      '123'
    );

    expect(
      component.checkoutForm.controls.postalCode.invalid
    ).toBe(true);
  });

  // 15. Validate required fields
  it('should mark required fields as invalid when empty', () => {
    expect(
      component.checkoutForm.controls.fullName.invalid
    ).toBe(true);

    expect(
      component.checkoutForm.controls.city.invalid
    ).toBe(true);

    expect(
      component.checkoutForm.controls.state.invalid
    ).toBe(true);
  });

  // 16. Return zero items when cart is unavailable
  it('should return zero total items when cart is null', () => {
    component.cart = null;

    expect(component.totalItems).toBe(0);
  });

  // 17. Return zero amount when cart is unavailable
  it('should return zero total amount when cart is null', () => {
    component.cart = null;

    expect(component.totalAmount).toBe(0);
  });

  // 18. Prevent duplicate checkout submissions
  it('should prevent duplicate checkout submissions', () => {
    fillValidForm();

    component.isSubmitting = true;

    component.checkout();

    expect(
      mockCheckoutService.createCheckoutRequest
    ).not.toHaveBeenCalled();

    expect(
      mockCheckoutService.placeOrder
    ).not.toHaveBeenCalled();
  });

  // 19. Handle null cart during checkout
  it('should display an error when cart is null', () => {
    component.cart = null;

    fillValidForm();
    component.checkout();

    expect(component.errorMessage).toBe(
      'Your cart is empty.'
    );

    expect(
      mockCheckoutService.placeOrder
    ).not.toHaveBeenCalled();
  });

  // 20. Use fallback message when checkout API has no error message
  it('should display fallback error when API error message is unavailable', () => {
    mockCheckoutService.placeOrder.mockReturnValue(
      throwError(() => ({
        error: {}
      }))
    );

    fillValidForm();
    component.checkout();

    expect(component.errorMessage).toBe(
      'Unable to place your order. Please try again.'
    );

    expect(component.isSubmitting).toBe(false);
  });

  // 21. Clear previous error when cart loads successfully
  it('should clear previous error when cart loads successfully', () => {
    component.errorMessage = 'Previous error';

    mockCartService.getCart.mockReturnValue(of(mockCart));

    component.loadCart();

    expect(component.errorMessage).toBe('');
    expect(component.cart).toEqual(mockCart);
    expect(component.isLoading).toBe(false);
  });

  // 22. Pass correct form values to checkout service
  it('should pass form values to checkout service', () => {
    fillValidForm();

    component.checkout();

    expect(
      mockCheckoutService.createCheckoutRequest
    ).toHaveBeenCalledWith(
      expect.objectContaining({
        fullName: 'Test Customer',
        phoneNumber: '9876543210',
        addressLines: ['12 Main Street'],
        city: 'Dindigul',
        state: 'Tamil Nadu',
        postalCode: '624001',
        paymentMethod: 'COD'
      })
    );
  });

});
