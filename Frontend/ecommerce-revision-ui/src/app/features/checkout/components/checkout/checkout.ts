
import {
  Component,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import {
  FormBuilder,
  FormArray,
  FormControl,
  Validators,
  ReactiveFormsModule
} from '@angular/forms';

import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';

import { CartService } from '../../../cart/services/cart';
import { Cart } from '../../../cart/models/cart.model';

import { CheckoutService } from '../../services/checkout';
import { CheckoutForm } from '../../models/checkout.model';
import { Order } from '../../../orders/models/order.model';

@Component({
  selector: 'app-checkout',
  imports: [
    ReactiveFormsModule,
    CurrencyPipe,
    RouterLink
  ],
  templateUrl: './checkout.html',
  styleUrl: './checkout.css'
})
export class CheckoutComponent implements OnInit {

  private readonly fb = inject(FormBuilder);
  private readonly cartService = inject(CartService);
  private readonly checkoutService = inject(CheckoutService);
  private readonly cdr = inject(ChangeDetectorRef);

  cart: Cart | null = null;
  createdOrder: Order | null = null;

  isLoading = false;
  isSubmitting = false;

  errorMessage = '';
  successMessage = '';

  checkoutForm = this.fb.group({
    fullName: ['', [
      Validators.required,
      Validators.minLength(3),
      Validators.maxLength(100)
    ]],

    phoneNumber: ['', [
      Validators.required,
      Validators.pattern(/^[6-9]\d{9}$/)
    ]],

    addressLines: this.fb.array([
      this.fb.control('', Validators.required)
    ]),

    city: ['', Validators.required],
    state: ['', Validators.required],

    postalCode: ['', [
      Validators.required,
      Validators.pattern(/^[1-9][0-9]{5}$/)
    ]],

    paymentMethod: ['CashOnDelivery', Validators.required]
  });

  ngOnInit(): void {
    this.loadCart();
  }

  get addressLines(): FormArray<FormControl<string | null>> {
    return this.checkoutForm.controls.addressLines;
  }

  addAddressLine(): void {
    this.addressLines.push(
      this.fb.control('', Validators.required)
    );
  }

  removeAddressLine(index: number): void {
    if (this.addressLines.length > 1) {
      this.addressLines.removeAt(index);
    }
  }

  loadCart(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.cartService.getCart().subscribe({
      next: (response) => {
        this.cart = response;
        this.isLoading = false;
        this.cdr.markForCheck();
      },

      error: (error) => {
        console.error('Error loading cart:', error);

        this.errorMessage =
          'Unable to load your cart. Please try again.';

        this.isLoading = false;
        this.cdr.markForCheck();
      }
    });
  }

  get totalItems(): number {
    return this.cart?.totalItems ?? 0;
  }

  get totalAmount(): number {
    return this.cart?.totalAmount ?? 0;
  }

  checkout(): void {

    this.errorMessage = '';
    this.successMessage = '';

    // Check whether the form is valid.
    if (this.checkoutForm.invalid) {
      this.checkoutForm.markAllAsTouched();
      return;
    }

    // Check whether the cart contains products.
    if (!this.cart || this.cart.items.length === 0) {
      this.errorMessage = 'Your cart is empty.';
      return;
    }

    // Prevent duplicate submissions.
    if (this.isSubmitting) {
      return;
    }

    const formValue = this.checkoutForm.getRawValue();

    // Convert form data into the CheckoutForm model.
    const checkoutFormData: CheckoutForm = {
      fullName: formValue.fullName ?? '',
      phoneNumber: formValue.phoneNumber ?? '',
      addressLines: formValue.addressLines.map(
        line => line ?? ''
      ),
      city: formValue.city ?? '',
      state: formValue.state ?? '',
      postalCode: formValue.postalCode ?? '',
      paymentMethod: formValue.paymentMethod ?? 'CashOnDelivery'
    };

    // Prepare the request using CheckoutService.
    const checkoutData =
      this.checkoutService.createCheckoutRequest(
        checkoutFormData
      );

    this.isSubmitting = true;

    // Submit the order using CheckoutService.
    this.checkoutService.placeOrder(checkoutData).subscribe({

      next: (response) => {
        this.createdOrder = response;

        this.successMessage =
          'Your order has been placed successfully!';

        this.isSubmitting = false;
        this.cdr.markForCheck();
      },

      error: (error) => {
        console.error('Checkout error:', error);

        this.errorMessage =
          error.error?.message ||
          'Unable to place your order. Please try again.';

        this.isSubmitting = false;
        this.cdr.markForCheck();
      }
    });
  }
}
