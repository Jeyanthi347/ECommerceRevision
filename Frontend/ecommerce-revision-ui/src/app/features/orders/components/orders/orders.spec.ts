
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { OrdersComponent } from './orders';
import { OrderService } from '../../services/order';
import { Order } from '../../models/order.model';

describe('OrdersComponent', () => {

  let component: OrdersComponent;
  let fixture: ComponentFixture<OrdersComponent>;

  const mockOrders: Order[] = [
    {
      orderId: 1,
      orderDate: '2026-12-10T10:00:00',
      totalAmount: 2500,
      orderStatus: 'Pending',
      deliveryAddress: 'Dindigul, Tamil Nadu',
      paymentMethod: 'COD',
      paymentStatus: 'Pending',
      items: [
        {
          orderItemId: 1,
          productId: 2,
          productName: 'Laptop',
          sku: 'LAP001',
          quantity: 1,
          unitPrice: 2500,
          subTotal: 2500
        }
      ]
    }
  ];

  const mockCancelledOrder: Order = {
    ...mockOrders[0],
    orderStatus: 'Cancelled'
  };

  const mockOrderService = {
    getMyOrders: vi.fn(),
    cancelOrder: vi.fn()
  };

  beforeEach(async () => {

    vi.clearAllMocks();

    mockOrderService.getMyOrders.mockReturnValue(of(mockOrders));
    mockOrderService.cancelOrder.mockReturnValue(of(mockCancelledOrder));

    await TestBed.configureTestingModule({
      imports: [OrdersComponent],
      providers: [
        provideRouter([]),
        {
          provide: OrderService,
          useValue: mockOrderService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(OrdersComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  // 1. Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // 2. Load orders during initialization
  it('should load customer orders during initialization', () => {

    fixture.detectChanges();

    expect(mockOrderService.getMyOrders).toHaveBeenCalled();
    expect(component.orders).toEqual(mockOrders);
    expect(component.isLoading).toBe(false);
  });

  // 3. Handle loading error
  it('should display an error when loading orders fails', () => {

    mockOrderService.getMyOrders.mockReturnValue(
      throwError(() => new Error('Server error'))
    );

    component.loadOrders();

    expect(component.errorMessage).toBe(
      'Unable to load your orders. Please try again.'
    );

    expect(component.isLoading).toBe(false);
  });

  // 4. Check whether orders exist
  it('should return true when customer has orders', () => {

    component.orders = [...mockOrders];

    expect(component.hasOrders).toBe(true);
  });

  // 5. Check empty orders
  it('should return false when customer has no orders', () => {

    component.orders = [];

    expect(component.hasOrders).toBe(false);
  });

  // 6. Allow cancellation for pending orders
  it('should allow cancellation of pending orders', () => {

    expect(component.canCancel(mockOrders[0])).toBe(true);
  });

  // 7. Prevent cancellation for delivered orders
  it('should not allow cancellation of delivered orders', () => {

    const order: Order = {
      ...mockOrders[0],
      orderStatus: 'Delivered'
    };

    expect(component.canCancel(order)).toBe(false);
  });

  // 8. Prevent cancellation for shipped orders
  it('should not allow cancellation of shipped orders', () => {

    const order: Order = {
      ...mockOrders[0],
      orderStatus: 'Shipped'
    };

    expect(component.canCancel(order)).toBe(false);
  });

  // 9. Pending status CSS class
  it('should return correct CSS class for pending status', () => {

    expect(component.getStatusClass('Pending')).toBe('status-pending');
  });

  // 10. Processing status CSS class
  it('should return correct CSS class for processing status', () => {

    expect(component.getStatusClass('Processing')).toBe('status-processing');
  });

  // 11. Shipped status CSS class
  it('should return correct CSS class for shipped status', () => {

    expect(component.getStatusClass('Shipped')).toBe('status-shipped');
  });

  // 12. Delivered status CSS class
  it('should return correct CSS class for delivered status', () => {

    expect(component.getStatusClass('Delivered')).toBe('status-delivered');
  });

  // 13. Cancelled status CSS class
  it('should return correct CSS class for cancelled status', () => {

    expect(component.getStatusClass('Cancelled')).toBe('status-cancelled');
  });

  // 14. Unknown status CSS class
  it('should return default CSS class for unknown status', () => {

    expect(component.getStatusClass('Unknown')).toBe('status-default');
  });

  // 15. Do not cancel when confirmation is rejected
  it('should not call cancellation API when cancellation is not confirmed', () => {

    vi.spyOn(window, 'confirm').mockReturnValue(false);

    component.orders = [...mockOrders];
    component.cancelOrder(mockOrders[0]);

    expect(mockOrderService.cancelOrder).not.toHaveBeenCalled();
  });

  // 16. Cancel order successfully
  it('should cancel an order successfully when confirmed', () => {

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    component.orders = [...mockOrders];
    component.cancelOrder(mockOrders[0]);

    expect(mockOrderService.cancelOrder).toHaveBeenCalledWith(1);

    expect(component.orders[0].orderStatus).toBe('Cancelled');

    expect(component.successMessage).toBe(
      'Order #1 cancelled successfully.'
    );

    expect(component.isCancelling).toBe(false);
  });

  // 17. Handle cancellation error
  it('should handle cancellation error', () => {

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    mockOrderService.cancelOrder.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Unable to cancel order'
        }
      }))
    );

    component.orders = [...mockOrders];
    component.cancelOrder(mockOrders[0]);

    expect(mockOrderService.cancelOrder).toHaveBeenCalledWith(1);

    expect(component.errorMessage).toBe('Unable to cancel order');

    expect(component.isCancelling).toBe(false);
  });

});
