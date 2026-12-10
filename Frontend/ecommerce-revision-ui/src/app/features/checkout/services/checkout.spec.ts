
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { CheckoutService } from './checkout';
import { OrderService } from '../../orders/services/order';

import { Order } from '../../orders/models/order.model';

describe('CheckoutService', () => {

  let service: CheckoutService;

  const mockOrderService = {
    checkout: vi.fn()
  };

  const mockOrder: Order = {
    orderId: 1,
    orderDate: '2026-12-10T10:00:00',
    totalAmount: 2500,
    orderStatus: 'Pending',
    deliveryAddress: 'Dindigul, Tamil Nadu',
    paymentMethod: 'COD',
    paymentStatus: 'Pending',
    items: []
  };

  beforeEach(() => {

    vi.clearAllMocks();

    mockOrderService.checkout.mockReturnValue(of(mockOrder));

    TestBed.configureTestingModule({
      providers: [
        CheckoutService,
        {
          provide: OrderService,
          useValue: mockOrderService
        }
      ]
    });

    service = TestBed.inject(CheckoutService);
  });

  // 1. Service creation
  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // 2. Create checkout request
  it('should convert checkout form into backend request', () => {

    const formData = {
      fullName: 'Test Customer',
      phoneNumber: '9876543210',
      addressLines: ['12 Main Street'],
      city: 'Dindigul',
      state: 'Tamil Nadu',
      postalCode: '624001',
      paymentMethod: 'COD'
    };

    const result = service.createCheckoutRequest(formData);

    expect(result).toEqual({
      deliveryAddress:
        'Test Customer, 9876543210, 12 Main Street, Dindigul, Tamil Nadu, 624001',
      paymentMethod: 'COD'
    });
  });

  // 3. Calculate checkout summary
  it('should calculate checkout summary', () => {

    const result = service.getCheckoutSummary(2, 5000);

    expect(result).toEqual({
      totalItems: 2,
      totalAmount: 5000
    });
  });

  // 4. Place order
  it('should place an order using OrderService', () => {

    const checkoutData = {
      deliveryAddress: 'Dindigul, Tamil Nadu',
      paymentMethod: 'COD'
    };

    service.placeOrder(checkoutData).subscribe(response => {
      expect(response).toEqual(mockOrder);
    });

    expect(mockOrderService.checkout).toHaveBeenCalledWith(
      checkoutData
    );
  });

});
