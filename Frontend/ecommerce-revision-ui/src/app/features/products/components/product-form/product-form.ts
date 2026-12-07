
import {
  Component,
  EventEmitter,
  Input,
  Output,
  OnInit,
  inject,
  ChangeDetectorRef
} from '@angular/core';

import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';

import { finalize } from 'rxjs';

import { ProductService } from '../../services/product';
import { CategoryService } from '../../../categories/services/category';

import {
  Product,
  CreateProduct
} from '../../models/product.model';

import { Category } from '../../../categories/models/category.model';

@Component({
  selector: 'app-product-form',
  imports: [ReactiveFormsModule],
  templateUrl: './product-form.html',
  styleUrl: './product-form.css',
})
export class ProductForm implements OnInit {

  private readonly fb = inject(FormBuilder);
  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(CategoryService);
  private readonly cdr = inject(ChangeDetectorRef);

  @Input() product: Product | null = null;

  @Output() productSaved = new EventEmitter<void>();
  @Output() cancelled = new EventEmitter<void>();

  categories: Category[] = [];

  isSubmitting = false;
  isLoadingCategories = false;
  errorMessage = '';

  productForm = this.fb.nonNullable.group({
    productName: [
      '',
      [
        Validators.required,
        Validators.minLength(2),
        Validators.maxLength(150)
      ]
    ],

    description: [
      '',
      Validators.maxLength(1000)
    ],

    sku: [
      '',
      [
        Validators.required,
        Validators.maxLength(50)
      ]
    ],

    price: [
      0,
      [
        Validators.required,
        Validators.min(0.01)
      ]
    ],

    stockQuantity: [
      0,
      [
        Validators.required,
        Validators.min(0)
      ]
    ],

    categoryId: [
      0,
      [
        Validators.required,
        Validators.min(1)
      ]
    ],

    isActive: [true]
  });

  ngOnInit(): void {

    this.loadCategories();

    if (this.product) {
      this.productForm.patchValue({
        productName: this.product.productName,
        description: this.product.description ?? '',
        sku: this.product.sku,
        price: this.product.price,
        stockQuantity: this.product.stockQuantity,
        categoryId: this.product.categoryId,
        isActive: this.product.isActive
      });
    }
  }

  // Form controls
  get productName() {
    return this.productForm.controls.productName;
  }

  get description() {
    return this.productForm.controls.description;
  }

  get sku() {
    return this.productForm.controls.sku;
  }

  get price() {
    return this.productForm.controls.price;
  }

  get stockQuantity() {
    return this.productForm.controls.stockQuantity;
  }

  get categoryId() {
    return this.productForm.controls.categoryId;
  }

  // Load categories for dropdown
  loadCategories(): void {

    this.isLoadingCategories = true;

    this.categoryService.getAllCategories()
      .pipe(
        finalize(() => {
          this.isLoadingCategories = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: (data) => {
          this.categories = data;
        },
        error: (error) => {
          console.error('Error loading categories:', error);
          this.errorMessage = 'Unable to load categories.';
          this.cdr.markForCheck();
        }
      });
  }

  // Submit product form
  onSubmit(): void {

    if (this.productForm.invalid) {
      this.productForm.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = '';

    const formValue = this.productForm.getRawValue();

    const productData: CreateProduct = {
      productName: formValue.productName.trim(),
      description: formValue.description.trim() || null,
      sku: formValue.sku.trim(),
      price: formValue.price,
      stockQuantity: formValue.stockQuantity,
      categoryId: formValue.categoryId
    };

    const request = this.product
      ? this.productService.updateProduct(
          this.product.productId,
          {
            ...productData,
            isActive: formValue.isActive
          }
        )
      : this.productService.createProduct(productData);

    request.pipe(
      finalize(() => {
        this.isSubmitting = false;
        this.cdr.markForCheck();
      })
    ).subscribe({
      next: () => {
        this.productSaved.emit();
      },
      error: (error) => {

        console.error('Error saving product:', error);

        this.errorMessage =
          error.status === 409
            ? 'A product with this SKU already exists.'
            : error.error?.message || 'Unable to save product. Please try again.';
      }
    });
  }

  // Cancel form
  onCancel(): void {
    this.cancelled.emit();
  }
}
