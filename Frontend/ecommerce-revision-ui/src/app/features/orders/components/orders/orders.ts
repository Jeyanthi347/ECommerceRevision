
import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import { CurrencyPipe, DatePipe, NgClass } from '@angular/common';
import { RouterLink } from '@angular/router';

import { OrderService } from '../../services/order';
import { Order } from '../../models/order.model';

@Component({
  selector: 'app-orders',
  imports: [CurrencyPipe, DatePipe, NgClass, RouterLink],
  templateUrl: './orders.html',
  styleUrl: './orders.css'
})
export class OrdersComponent implements OnInit {

  private readonly orderService = inject(OrderService);
  private readonly cdr = inject(ChangeDetectorRef);

  orders: Order[] = [];

  isLoading = false;
  isCancelling = false;

  errorMessage = '';
  successMessage = '';

  ngOnInit(): void {
    this.loadOrders();
  }

  // Load customer's orders
  loadOrders(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.orderService.getMyOrders().subscribe({
      next: (response) => {
        this.orders = response;
        this.isLoading = false;
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Error loading orders:', error);

        this.errorMessage =
          'Unable to load your orders. Please try again.';

        this.isLoading = false;
        this.cdr.markForCheck();
      }
    });
  }

  // Cancel a pending order
  cancelOrder(order: Order): void {

    if (!this.canCancel(order) || this.isCancelling) {
      return;
    }

    const confirmed = window.confirm(
      `Are you sure you want to cancel Order #${order.orderId}?`
    );

    if (!confirmed) {
      return;
    }

    this.isCancelling = true;
    this.errorMessage = '';
    this.successMessage = '';

    this.orderService.cancelOrder(order.orderId).subscribe({
      next: (response) => {

        const index = this.orders.findIndex(
          item => item.orderId === order.orderId
        );

        if (index !== -1) {
          this.orders[index] = response;
        }

        this.successMessage =
          `Order #${order.orderId} cancelled successfully.`;

        this.isCancelling = false;
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Error cancelling order:', error);

        this.errorMessage =
          error.error?.message ||
          'Unable to cancel this order. Please try again.';

        this.isCancelling = false;
        this.cdr.markForCheck();
      }
    });
  }

  // Check whether customer has orders
  get hasOrders(): boolean {
    return this.orders.length > 0;
  }

  // Check whether an order can be cancelled
  canCancel(order: Order): boolean {
    return order.orderStatus.toLowerCase() === 'pending';
  }

  // Get CSS class based on order status
  getStatusClass(status: string): string {

    switch (status.toLowerCase()) {
      case 'pending':
        return 'status-pending';

      case 'processing':
        return 'status-processing';

      case 'shipped':
        return 'status-shipped';

      case 'delivered':
        return 'status-delivered';

      case 'cancelled':
        return 'status-cancelled';

      default:
        return 'status-default';
    }
  }
}
