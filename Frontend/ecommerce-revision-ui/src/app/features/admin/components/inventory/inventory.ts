
import { Component, OnInit, inject, signal, computed, effect } from '@angular/core';
import { CommonModule, DOCUMENT } from '@angular/common';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
  AbstractControl,
  ValidationErrors
} from '@angular/forms';

import { InventoryService } from '../../services/inventory.service';

import {
  Inventory,
  StockAdjustmentRequest
} from '../../models/inventory.model';

type InventoryView = 'all' | 'low' | 'out';

@Component({
  selector: 'app-inventory',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule
  ],
  templateUrl: './inventory.html',
  styleUrl: './inventory.css'
})
export class InventoryComponent implements OnInit {

  private readonly inventoryService = inject(InventoryService);
  private readonly fb = inject(FormBuilder);
  private readonly document = inject(DOCUMENT);

  // Shared inventory state.
  inventory = signal<Inventory[]>([]);

  // Loading and message states.
  loading = signal<boolean>(false);
  saving = signal<boolean>(false);
  errorMessage = signal<string>('');
  successMessage = signal<string>('');

  // Selected inventory view.
  selectedView = signal<InventoryView>('all');

  // Computed inventory statistics.
  totalProducts = computed(() => this.inventory().length);

  lowStockCount = computed(
    () => this.inventory().filter(item => item.isLowStock).length
  );

  outOfStockCount = computed(
    () => this.inventory().filter(item => item.isOutOfStock).length
  );

  totalAvailableStock = computed(
    () => this.inventory().reduce(
      (total, item) => total + item.availableStock,
      0
    )
  );

  // Inventory list changes according to the selected filter.
  filteredInventory = computed(() => {

    const items = this.inventory();

    switch (this.selectedView()) {

      case 'low':
        return items.filter(item => item.isLowStock);

      case 'out':
        return items.filter(item => item.isOutOfStock);

      default:
        return items;
    }
  });

  // Stock adjustment form.
  adjustmentForm = this.fb.nonNullable.group({

    productId: [
      0,
      [
        Validators.required,
        Validators.min(1)
      ]
    ],

    quantity: [
      1,
      [
        Validators.required,
        Validators.pattern(/^-?\d+$/),
        this.nonZeroQuantityValidator
      ]
    ],

    reason: ['']

  });

  constructor() {

    // Effect: update the browser title when low-stock count changes.
    effect(() => {

      const lowStock = this.lowStockCount();

      this.document.title =
        lowStock > 0
          ? `Inventory (${lowStock} Low Stock) | Trendora`
          : 'Inventory Management | Trendora';

    });

  }

  ngOnInit(): void {
    this.loadInventory();
  }

  // Quantity must be an integer and cannot be zero.
  private nonZeroQuantityValidator(
    control: AbstractControl
  ): ValidationErrors | null {

    const value = Number(control.value);

    if (!Number.isInteger(value) || value === 0) {
      return { invalidQuantity: true };
    }

    return null;
  }

  // Load inventory records from the backend.
  loadInventory(): void {

    this.loading.set(true);
    this.errorMessage.set('');

    this.inventoryService.getAll().subscribe({

      next: (response) => {

        this.inventory.set(response);

        this.loading.set(false);

      },

      error: (error) => {

        console.error('Inventory loading error:', error);

        this.errorMessage.set(
          'Unable to load inventory. Please try again.'
        );

        this.loading.set(false);

      }

    });

  }

  // Change inventory filter.
  changeView(view: InventoryView): void {

    this.selectedView.set(view);

    this.successMessage.set('');
    this.errorMessage.set('');

  }

  // Adjust product stock.
  adjustStock(): void {

    if (this.adjustmentForm.invalid) {

      this.adjustmentForm.markAllAsTouched();

      return;
    }

    const formValue = this.adjustmentForm.getRawValue();

    const request: StockAdjustmentRequest = {
      quantity: Number(formValue.quantity),
      reason: formValue.reason.trim()
    };

    const productId = Number(formValue.productId);

    this.saving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    this.inventoryService.adjustStock(
      productId,
      request
    ).subscribe({

      next: (response) => {

        this.successMessage.set(
          `Stock updated successfully for ${response.productName}.`
        );

        this.adjustmentForm.reset({
          productId: 0,
          quantity: 1,
          reason: ''
        });

        this.saving.set(false);

        // Refresh inventory with updated backend values.
        this.loadInventory();

      },

      error: (error) => {

        console.error('Stock adjustment error:', error);

        const message =
          error.error?.message ??
          error.error?.title ??
          'Unable to adjust stock. Please check the quantity and try again.';

        this.errorMessage.set(message);

        this.saving.set(false);

      }

    });

  }

}
