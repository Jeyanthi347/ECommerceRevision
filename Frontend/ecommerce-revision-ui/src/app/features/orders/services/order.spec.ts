
import { TestBed } from '@angular/core/testing';
import {
  provideHttpClient
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import { OrderService } from './order';

import {
  Order,
  CheckoutRequest,
  UpdateOrderStatus
} from '../models/order.model';

import { environment } from '../../../../environments/environment';

describe('OrderService', () => {

  let service: OrderService;
  let httpMock: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/orders`;

  const mockOrder: Order = {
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
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        OrderService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(OrderService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  // 1. Service creation
  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // 2. Checkout success
  it('should place an order successfully', () => {

    const checkoutData: CheckoutRequest = {
      deliveryAddress: 'Dindigul, Tamil Nadu',
      paymentMethod: 'COD'
    };

    service.checkout(checkoutData).subscribe(response => {
      expect(response).toEqual(mockOrder);
    });

    const request = httpMock.expectOne(`${apiUrl}/checkout`);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(checkoutData);

    request.flush(mockOrder);
  });

  // 3. Checkout error
  it('should handle checkout HTTP errors', () => {

    const checkoutData: CheckoutRequest = {
      deliveryAddress: 'Dindigul, Tamil Nadu',
      paymentMethod: 'COD'
    };

    service.checkout(checkoutData).subscribe({
      next: () => {
        throw new Error('Expected checkout to fail');
      },
      error: error => {
        expect(error.status).toBe(400);
      }
    });

    const request = httpMock.expectOne(`${apiUrl}/checkout`);

    request.flush(
      { message: 'Checkout failed' },
      { status: 400, statusText: 'Bad Request' }
    );
  });

  // 4. Get customer orders
  it('should retrieve customer orders', () => {

    service.getMyOrders().subscribe(response => {
      expect(response).toEqual([mockOrder]);
    });

    const request = httpMock.expectOne(`${apiUrl}/my-orders`);

    expect(request.request.method).toBe('GET');

    request.flush([mockOrder]);
  });

  // 5. Empty customer orders
  it('should return an empty list when the customer has no orders', () => {

    service.getMyOrders().subscribe(response => {
      expect(response).toEqual([]);
      expect(response.length).toBe(0);
    });

    const request = httpMock.expectOne(`${apiUrl}/my-orders`);

    request.flush([]);
  });

  // 6. Get customer order by ID
  it('should retrieve a customer order by ID', () => {

    service.getMyOrderById(1).subscribe(response => {
      expect(response).toEqual(mockOrder);
    });

    const request = httpMock.expectOne(`${apiUrl}/my-orders/1`);

    expect(request.request.method).toBe('GET');

    request.flush(mockOrder);
  });

  // 7. Get order by ID error
  it('should handle errors when retrieving an order by ID', () => {

    service.getMyOrderById(999).subscribe({
      next: () => {
        throw new Error('Expected request to fail');
      },
      error: error => {
        expect(error.status).toBe(404);
      }
    });

    const request = httpMock.expectOne(`${apiUrl}/my-orders/999`);

    request.flush(
      { message: 'Order not found' },
      { status: 404, statusText: 'Not Found' }
    );
  });

  // 8. Cancel order
  it('should cancel an order successfully', () => {

    const cancelledOrder: Order = {
      ...mockOrder,
      orderStatus: 'Cancelled'
    };

    service.cancelOrder(1).subscribe(response => {
      expect(response).toEqual(cancelledOrder);
    });

    const request = httpMock.expectOne(`${apiUrl}/1/cancel`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({});

    request.flush(cancelledOrder);
  });

  // 9. Cancel order error
  it('should handle order cancellation errors', () => {

    service.cancelOrder(1).subscribe({
      next: () => {
        throw new Error('Expected cancellation to fail');
      },
      error: error => {
        expect(error.status).toBe(400);
      }
    });

    const request = httpMock.expectOne(`${apiUrl}/1/cancel`);

    request.flush(
      { message: 'Order cannot be cancelled' },
      { status: 400, statusText: 'Bad Request' }
    );
  });

  // 10. Get all orders
  it('should retrieve all orders for Admin', () => {

    service.getAllOrders().subscribe(response => {
      expect(response).toEqual([mockOrder]);
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush([mockOrder]);
  });

  // 11. Empty Admin orders
  it('should return an empty list when there are no orders', () => {

    service.getAllOrders().subscribe(response => {
      expect(response).toEqual([]);
      expect(response.length).toBe(0);
    });

    const request = httpMock.expectOne(apiUrl);

    request.flush([]);
  });

  // 12. Update order status
  it('should update order status successfully', () => {

    const statusData: UpdateOrderStatus = {
      orderStatus: 'Processing'
    };

    const updatedOrder: Order = {
      ...mockOrder,
      orderStatus: 'Processing'
    };

    service.updateOrderStatus(1, statusData).subscribe(response => {
      expect(response).toEqual(updatedOrder);
    });

    const request = httpMock.expectOne(`${apiUrl}/1/status`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(statusData);

    request.flush(updatedOrder);
  });

  // 13. Update order status error
  it('should handle order status update errors', () => {

    const statusData: UpdateOrderStatus = {
      orderStatus: 'InvalidStatus'
    };

    service.updateOrderStatus(1, statusData).subscribe({
      next: () => {
        throw new Error('Expected status update to fail');
      },
      error: error => {
        expect(error.status).toBe(400);
      }
    });

    const request = httpMock.expectOne(`${apiUrl}/1/status`);

    request.flush(
      { message: 'Invalid order status' },
      { status: 400, statusText: 'Bad Request' }
    );
  });

});
