
import {
  Component,
  EventEmitter,
  Output,
  Input,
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

import { CategoryService } from '../../services/category';
import { Category } from '../../models/category.model';

@Component({
  selector: 'app-category-form',
  imports: [ReactiveFormsModule],
  templateUrl: './category-form.html',
  styleUrl: './category-form.css',
})
export class CategoryForm implements OnInit {

  private readonly fb = inject(FormBuilder);
  private readonly categoryService = inject(CategoryService);
  private readonly cdr = inject(ChangeDetectorRef);

  @Input() category: Category | null = null;

  @Output() categorySaved = new EventEmitter<void>();
  @Output() cancelled = new EventEmitter<void>();

  isSubmitting = false;
  errorMessage = '';

  categoryForm = this.fb.nonNullable.group({
    categoryName: [
      '',
      [
        Validators.required,
        Validators.minLength(2),
        Validators.maxLength(100)
      ]
    ],
    description: [
      '',
      Validators.maxLength(500)
    ]
  });

  ngOnInit(): void {
    if (this.category) {
      this.categoryForm.patchValue({
        categoryName: this.category.categoryName,
        description: this.category.description ?? ''
      });
    }
  }

  get categoryName() {
    return this.categoryForm.controls.categoryName;
  }

  get description() {
    return this.categoryForm.controls.description;
  }

  onSubmit(): void {

    if (this.categoryForm.invalid) {
      this.categoryForm.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = '';

    const categoryData = {
      categoryName: this.categoryName.value.trim(),
      description: this.description.value.trim() || null
    };

    const request = this.category
      ? this.categoryService.updateCategory(
          this.category.categoryId,
          categoryData
        )
      : this.categoryService.createCategory(categoryData);

    request.pipe(
      finalize(() => {
        this.isSubmitting = false;
        this.cdr.markForCheck();
      })
    ).subscribe({
      next: () => {
        this.categorySaved.emit();
      },
      error: (error) => {
        console.error('Error saving category:', error);

        this.errorMessage =
          error.status === 409
            ? 'A category with this name already exists.'
            : error.error?.message || 'Unable to save category. Please try again.';
      }
    });
  }

  onCancel(): void {
    this.cancelled.emit();
  }
}
