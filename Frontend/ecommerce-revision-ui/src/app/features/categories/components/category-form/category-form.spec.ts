
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { CategoryForm } from './category-form';
import { CategoryService } from '../../services/category';
import { Category } from '../../models/category.model';

describe('CategoryForm', () => {

  let component: CategoryForm;
  let fixture: ComponentFixture<CategoryForm>;

  let categoryService: {
    createCategory: ReturnType<typeof vi.fn>;
    updateCategory: ReturnType<typeof vi.fn>;
  };

  const mockCategory: Category = {
    categoryId: 1,
    categoryName: 'Electronics',
    description: 'Electronic products'
  };

  beforeEach(async () => {

    categoryService = {
      createCategory: vi.fn(),
      updateCategory: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [CategoryForm],
      providers: [
        {
          provide: CategoryService,
          useValue: categoryService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(CategoryForm);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // Test 1: Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // Test 2: Form initialization
  it('should initialize the category form with empty values', () => {
    expect(component.categoryForm.value).toEqual({
      categoryName: '',
      description: ''
    });
  });

  // Test 3: Category name is required
  it('should mark category name as invalid when empty', () => {
    component.categoryName.setValue('');

    expect(component.categoryName.hasError('required')).toBe(true);
  });

  // Test 4: Category name minimum length
  it('should reject category names shorter than 2 characters', () => {
    component.categoryName.setValue('A');

    expect(component.categoryName.hasError('minlength')).toBe(true);
  });

  // Test 5: Category name maximum length
  it('should reject category names longer than 100 characters', () => {
    component.categoryName.setValue('A'.repeat(101));

    expect(component.categoryName.hasError('maxlength')).toBe(true);
  });

  // Test 6: Description maximum length
  it('should reject descriptions longer than 500 characters', () => {
    component.description.setValue('A'.repeat(501));

    expect(component.description.hasError('maxlength')).toBe(true);
  });

  // Test 7: Create a category successfully
  it('should create a new category with valid form data', () => {

    categoryService.createCategory.mockReturnValue(of(mockCategory));

    const savedSpy = vi.spyOn(component.categorySaved, 'emit');

    component.categoryForm.setValue({
      categoryName: '  Electronics  ',
      description: '  Electronic products  '
    });

    component.onSubmit();

    expect(categoryService.createCategory).toHaveBeenCalledWith({
      categoryName: 'Electronics',
      description: 'Electronic products'
    });

    expect(savedSpy).toHaveBeenCalled();
    expect(component.isSubmitting).toBe(false);
  });

  // Test 8: Prevent submission with invalid data
  it('should not call the service when the form is invalid', () => {

    component.categoryForm.setValue({
      categoryName: '',
      description: ''
    });

    component.onSubmit();

    expect(categoryService.createCategory).not.toHaveBeenCalled();
    expect(categoryService.updateCategory).not.toHaveBeenCalled();
    expect(component.categoryForm.controls.categoryName.touched).toBe(true);
  });

  // Test 9: Update an existing category
  it('should update an existing category', () => {

    component.category = mockCategory;

    component.ngOnInit();

    categoryService.updateCategory.mockReturnValue(of(mockCategory));

    const savedSpy = vi.spyOn(component.categorySaved, 'emit');

    component.categoryForm.setValue({
      categoryName: 'Updated Electronics',
      description: 'Updated description'
    });

    component.onSubmit();

    expect(categoryService.updateCategory).toHaveBeenCalledWith(
      1,
      {
        categoryName: 'Updated Electronics',
        description: 'Updated description'
      }
    );

    expect(savedSpy).toHaveBeenCalled();
  });

  // Test 10: Handle duplicate category error
  it('should display an error when category already exists', () => {

    categoryService.createCategory.mockReturnValue(
      throwError(() => ({ status: 409 }))
    );

    component.categoryForm.setValue({
      categoryName: 'Electronics',
      description: ''
    });

    component.onSubmit();

    expect(component.errorMessage).toBe(
      'A category with this name already exists.'
    );
  });

  // Test 11: Handle general API error
  it('should display a general error when saving fails', () => {

    categoryService.createCategory.mockReturnValue(
      throwError(() => ({ status: 500 }))
    );

    component.categoryForm.setValue({
      categoryName: 'Books',
      description: ''
    });

    component.onSubmit();

    expect(component.errorMessage).toBe(
      'Unable to save category. Please try again.'
    );
  });

  // Test 12: Cancel category form
  it('should emit cancelled event when cancel is called', () => {

    const cancelledSpy = vi.spyOn(component.cancelled, 'emit');

    component.onCancel();

    expect(cancelledSpy).toHaveBeenCalled();
  });

});
