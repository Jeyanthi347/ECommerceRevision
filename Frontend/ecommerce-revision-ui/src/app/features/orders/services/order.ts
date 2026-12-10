
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import {
  Order,
  CheckoutRequest,
  UpdateOrderStatus
} from '../models/order.model';

import { environment } from '../../../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class OrderService {

  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/orders`;

  // Place an order using the logged-in customer's cart
  checkout(data: CheckoutRequest): Observable<Order> {
    return this.http.post<Order>(
      `${this.apiUrl}/checkout`,
      data
    );
  }

  // Get all orders belonging to the logged-in customer
  getMyOrders(): Observable<Order[]> {
    return this.http.get<Order[]>(
      `${this.apiUrl}/my-orders`
    );
  }

  // Get a specific order belonging to the logged-in customer
  getMyOrderById(orderId: number): Observable<Order> {
    return this.http.get<Order>(
      `${this.apiUrl}/my-orders/${orderId}`
    );
  }

  // Cancel a pending customer order
  cancelOrder(orderId: number): Observable<Order> {
    return this.http.put<Order>(
      `${this.apiUrl}/${orderId}/cancel`,
      {}
    );
  }

  // Admin: Get all customer orders
  getAllOrders(): Observable<Order[]> {
    return this.http.get<Order[]>(
      this.apiUrl
    );
  }

  // Admin: Update an order's status
  updateOrderStatus(
    orderId: number,
    data: UpdateOrderStatus
  ): Observable<Order> {
    return this.http.put<Order>(
      `${this.apiUrl}/${orderId}/status`,
      data
    );
  }
}
