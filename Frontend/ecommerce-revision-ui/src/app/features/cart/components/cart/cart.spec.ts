
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { CartComponent } from './cart';
import { CartService } from '../../services/cart';
import { Cart, CartItem } from '../../models/cart.model';

describe('CartComponent', () => {

  let component: CartComponent;
  let fixture: ComponentFixture<CartComponent>;

  const mockCart: Cart = {
    cartId: 1,
    items: [
      {
        cartItemId: 1,
        productId: 2,
        productName: 'Dell Inspiron Laptop',
        sku: 'LAP001',
        unitPrice: 55000,
        quantity: 2,
        subTotal: 110000
      }
    ],
    totalItems: 2,
    totalAmount: 110000
  };

  const emptyCart: Cart = {
    cartId: 1,
    items: [],
    totalItems: 0,
    totalAmount: 0
  };

  const mockCartService = {
    getCart: vi.fn(),
    updateCartItem: vi.fn(),
    removeCartItem: vi.fn()
  };

  beforeEach(async () => {

    vi.clearAllMocks();

    mockCartService.getCart.mockReturnValue(of(mockCart));
    mockCartService.updateCartItem.mockReturnValue(of(mockCart));
    mockCartService.removeCartItem.mockReturnValue(of(emptyCart));

    await TestBed.configureTestingModule({
      imports: [CartComponent],
      providers: [
        provideRouter([]),
        {
          provide: CartService,
          useValue: mockCartService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(CartComponent);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // 1. Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // 2. Load cart during initialization
  it('should load the customer cart during initialization', () => {
    expect(mockCartService.getCart).toHaveBeenCalled();
    expect(component.cart).toEqual(mockCart);
  });

  // 3. Handle cart loading error
  it('should display an error when loading the cart fails', () => {
    mockCartService.getCart.mockReturnValue(
      throwError(() => new Error('Server error'))
    );

    component.loadCart();

    expect(component.errorMessage).toBe(
      'Unable to load your cart. Please try again.'
    );
    expect(component.isLoading).toBe(false);
  });

  // 4. Increase product quantity
  it('should increase the product quantity', () => {
    const item = mockCart.items[0];

    component.increaseQuantity(item);

    expect(mockCartService.updateCartItem).toHaveBeenCalledWith(
      item.productId,
      { quantity: 3 }
    );
  });

  // 5. Decrease product quantity
  it('should decrease the product quantity', () => {
    const item = mockCart.items[0];

    component.decreaseQuantity(item);

    expect(mockCartService.updateCartItem).toHaveBeenCalledWith(
      item.productId,
      { quantity: 1 }
    );
  });

  // 6. Prevent quantity from going below one
  it('should not decrease quantity below one', () => {
    const item: CartItem = {
      ...mockCart.items[0],
      quantity: 1
    };

    component.decreaseQuantity(item);

    expect(mockCartService.updateCartItem).not.toHaveBeenCalled();
  });

  // 7. Prevent quantity from exceeding 100
  it('should not increase quantity above 100', () => {
    const item: CartItem = {
      ...mockCart.items[0],
      quantity: 100
    };

    component.increaseQuantity(item);

    expect(mockCartService.updateCartItem).not.toHaveBeenCalled();
  });

  // 8. Update cart quantity successfully
  it('should update the cart after changing product quantity', () => {
    component.updateQuantity(mockCart.items[0], 5);

    expect(component.cart).toEqual(mockCart);
    expect(component.isUpdating).toBe(false);
  });

  // 9. Handle quantity update error
  it('should display an error when updating quantity fails', () => {
    mockCartService.updateCartItem.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Quantity exceeds available stock'
        }
      }))
    );

    component.updateQuantity(mockCart.items[0], 10);

    expect(component.errorMessage).toBe(
      'Quantity exceeds available stock'
    );
    expect(component.isUpdating).toBe(false);
  });

  // 10. Remove product from cart
  it('should remove a product from the cart successfully', () => {
    const item = mockCart.items[0];

    component.removeItem(item);

    expect(mockCartService.removeCartItem).toHaveBeenCalledWith(
      item.productId
    );

    expect(component.cart).toEqual(emptyCart);
    expect(component.successMessage).toBe(
      'Dell Inspiron Laptop removed from cart.'
    );
  });

  // 11. Handle remove item error
  it('should display an error when removing a product fails', () => {
    mockCartService.removeCartItem.mockReturnValue(
      throwError(() => new Error('Server error'))
    );

    component.removeItem(mockCart.items[0]);

    expect(component.errorMessage).toBe(
      'Unable to remove this product.'
    );
  });

  // 12. Check whether cart is empty
  it('should return true when the cart has no items', () => {
    component.cart = emptyCart;

    expect(component.isCartEmpty).toBe(true);
  });

  // 13. Check whether cart contains products
  it('should return false when the cart contains products', () => {
    component.cart = mockCart;

    expect(component.isCartEmpty).toBe(false);
  });

});
