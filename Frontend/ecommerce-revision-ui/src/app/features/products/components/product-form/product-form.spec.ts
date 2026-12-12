
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { ProductForm } from './product-form';
import { ProductService } from '../../services/product';
import { CategoryService } from '../../../categories/services/category';

import { Product } from '../../models/product.model';
import { Category } from '../../../categories/models/category.model';

describe('ProductForm', () => {

  let component: ProductForm;
  let fixture: ComponentFixture<ProductForm>;

  let productService: {
    createProduct: ReturnType<typeof vi.fn>;
    updateProduct: ReturnType<typeof vi.fn>;
  };

  let categoryService: {
    getAllCategories: ReturnType<typeof vi.fn>;
  };

  const mockCategory: Category = {
    categoryId: 1,
    categoryName: 'Electronics',
    description: 'Electronic products'
  };

  const mockCategories: Category[] = [
    mockCategory,
    {
      categoryId: 2,
      categoryName: 'Fashion',
      description: 'Fashion products'
    }
  ];

  const mockProduct: Product = {
    productId: 1,
    productName: 'Dell Laptop',
    description: 'Business laptop',
    sku: 'LAP001',
    price: 55000,
    stockQuantity: 15,
    categoryId: 1,
    categoryName: 'Electronics',
    isActive: true,
    createdAt: '2026-12-07T10:00:00'
  };

  beforeEach(async () => {

    productService = {
      createProduct: vi.fn(),
      updateProduct: vi.fn()
    };

    categoryService = {
      getAllCategories: vi.fn()
    };

    categoryService.getAllCategories.mockReturnValue(
      of(mockCategories)
    );

    await TestBed.configureTestingModule({
      imports: [ProductForm],
      providers: [
        {
          provide: ProductService,
          useValue: productService
        },
        {
          provide: CategoryService,
          useValue: categoryService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(ProductForm);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // Test 1: Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // Test 2: Form initialization
  it('should initialize the product form with default values', () => {
    expect(component.productForm.value).toEqual({
      productName: '',
      description: '',
      sku: '',
      price: 0,
      stockQuantity: 0,
      categoryId: 0,
      isActive: true
    });
  });

  // Test 3: Load categories
  it('should load categories when component initializes', () => {
    expect(categoryService.getAllCategories).toHaveBeenCalled();
    expect(component.categories).toEqual(mockCategories);
    expect(component.isLoadingCategories).toBe(false);
  });

  // Test 4: Product name is required
  it('should mark product name as invalid when empty', () => {
    component.productName.setValue('');

    expect(component.productName.hasError('required')).toBe(true);
  });

  // Test 5: Product name minimum length
  it('should reject product names shorter than 2 characters', () => {
    component.productName.setValue('A');

    expect(component.productName.hasError('minlength')).toBe(true);
  });

  // Test 6: SKU is required
  it('should mark SKU as invalid when empty', () => {
    component.sku.setValue('');

    expect(component.sku.hasError('required')).toBe(true);
  });

  // Test 7: Price must be greater than zero
  it('should reject a price of zero', () => {
    component.price.setValue(0);

    expect(component.price.hasError('min')).toBe(true);
  });

  // Test 8: Stock quantity cannot be negative
  it('should reject negative stock quantity', () => {
    component.stockQuantity.setValue(-1);

    expect(component.stockQuantity.hasError('min')).toBe(true);
  });

  // Test 9: Category selection is required
  it('should reject an invalid category ID', () => {
    component.categoryId.setValue(0);

    expect(component.categoryId.hasError('min')).toBe(true);
  });

  // Test 10: Create product successfully
  it('should create a new product with valid form data', () => {

    productService.createProduct.mockReturnValue(of(mockProduct));

    const savedSpy = vi.spyOn(component.productSaved, 'emit');

    component.productForm.setValue({
      productName: '  Dell Laptop  ',
      description: '  Business laptop  ',
      sku: '  LAP001  ',
      price: 55000,
      stockQuantity: 15,
      categoryId: 1,
      isActive: true
    });

    component.onSubmit();

    expect(productService.createProduct).toHaveBeenCalledWith({
      productName: 'Dell Laptop',
      description: 'Business laptop',
      sku: 'LAP001',
      price: 55000,
      stockQuantity: 15,
      categoryId: 1
    });

    expect(savedSpy).toHaveBeenCalled();
    expect(component.isSubmitting).toBe(false);
  });

  // Test 11: Prevent submission with invalid data
  it('should not call the service when the form is invalid', () => {

    component.productForm.setValue({
      productName: '',
      description: '',
      sku: '',
      price: 0,
      stockQuantity: 0,
      categoryId: 0,
      isActive: true
    });

    component.onSubmit();

    expect(productService.createProduct).not.toHaveBeenCalled();
    expect(productService.updateProduct).not.toHaveBeenCalled();
    expect(component.productForm.controls.productName.touched).toBe(true);
  });

  // Test 12: Update an existing product
  it('should update an existing product', () => {

    component.product = mockProduct;

    component.ngOnInit();

    productService.updateProduct.mockReturnValue(of(mockProduct));

    const savedSpy = vi.spyOn(component.productSaved, 'emit');

    component.productForm.setValue({
      productName: 'Updated Dell Laptop',
      description: 'Updated laptop',
      sku: 'LAP001',
      price: 60000,
      stockQuantity: 20,
      categoryId: 1,
      isActive: false
    });

    component.onSubmit();

    expect(productService.updateProduct).toHaveBeenCalledWith(
      1,
      {
        productName: 'Updated Dell Laptop',
        description: 'Updated laptop',
        sku: 'LAP001',
        price: 60000,
        stockQuantity: 20,
        categoryId: 1,
        isActive: false
      }
    );

    expect(savedSpy).toHaveBeenCalled();
  });

  // Test 13: Handle duplicate SKU error
  it('should display an error when SKU already exists', () => {

    productService.createProduct.mockReturnValue(
      throwError(() => ({ status: 409 }))
    );

    component.productForm.setValue({
      productName: 'Dell Laptop',
      description: '',
      sku: 'LAP001',
      price: 55000,
      stockQuantity: 15,
      categoryId: 1,
      isActive: true
    });

    component.onSubmit();

    expect(component.errorMessage).toBe(
      'A product with this SKU already exists.'
    );
  });

  // Test 14: Handle general API error
  it('should display a general error when saving fails', () => {

    productService.createProduct.mockReturnValue(
      throwError(() => ({ status: 500 }))
    );

    component.productForm.setValue({
      productName: 'Books',
      description: '',
      sku: 'BOOK001',
      price: 500,
      stockQuantity: 10,
      categoryId: 1,
      isActive: true
    });

    component.onSubmit();

    expect(component.errorMessage).toBe(
      'Unable to save product. Please try again.'
    );
  });

  // Test 15: Cancel product form
  it('should emit cancelled event when cancel is called', () => {

    const cancelledSpy = vi.spyOn(component.cancelled, 'emit');

    component.onCancel();

    expect(cancelledSpy).toHaveBeenCalled();
  });

  // Test 16: Product name maximum length
  it('should reject product names longer than 150 characters', () => {
    component.productName.setValue('A'.repeat(151));

    expect(component.productName.hasError('maxlength')).toBe(true);
  });

  // Test 17: Description maximum length
  it('should reject descriptions longer than 1000 characters', () => {
    component.description.setValue('A'.repeat(1001));

    expect(component.description.hasError('maxlength')).toBe(true);
  });

  // Test 18: SKU maximum length
  it('should reject SKUs longer than 50 characters', () => {
    component.sku.setValue('A'.repeat(51));

    expect(component.sku.hasError('maxlength')).toBe(true);
  });

  // Test 19: Reject negative price
  it('should reject a negative product price', () => {
    component.price.setValue(-10);

    expect(component.price.hasError('min')).toBe(true);
  });

  // Test 20: Allow zero stock
  it('should allow zero stock quantity', () => {
    component.stockQuantity.setValue(0);

    expect(component.stockQuantity.valid).toBe(true);
  });

  // Test 21: Populate form when editing a product
  it('should populate the form with existing product details', () => {
    component.product = mockProduct;

    component.ngOnInit();

    expect(component.productForm.getRawValue()).toEqual({
      productName: 'Dell Laptop',
      description: 'Business laptop',
      sku: 'LAP001',
      price: 55000,
      stockQuantity: 15,
      categoryId: 1,
      isActive: true
    });
  });

  // Test 22: Handle null description while editing
  it('should use an empty description when the existing product description is null', () => {
    component.product = {
      ...mockProduct,
      description: null
    };

    component.ngOnInit();

    expect(component.description.value).toBe('');
  });

  // Test 23: Convert blank description to null
  it('should send null when creating a product with an empty description', () => {
    productService.createProduct.mockReturnValue(of(mockProduct));

    component.productForm.setValue({
      productName: 'Books',
      description: '   ',
      sku: 'BOOK001',
      price: 500,
      stockQuantity: 10,
      categoryId: 1,
      isActive: true
    });

    component.onSubmit();

    expect(productService.createProduct).toHaveBeenCalledWith(
      expect.objectContaining({
        description: null
      })
    );
  });

  // Test 24: Handle category loading error
  it('should display an error when categories cannot be loaded', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => {});

    categoryService.getAllCategories.mockReturnValue(
      throwError(() => new Error('Category server error'))
    );

    component.loadCategories();

    expect(component.errorMessage).toBe(
      'Unable to load categories.'
    );

    expect(component.isLoadingCategories).toBe(false);
    expect(consoleError).toHaveBeenCalled();

    consoleError.mockRestore();
  });

  // Test 25: Finish category loading after successful response
  it('should finish category loading after categories are received', () => {
    component.isLoadingCategories = true;

    component.loadCategories();

    expect(component.categories).toEqual(mockCategories);
    expect(component.isLoadingCategories).toBe(false);
  });

  // Test 26: Handle duplicate SKU while updating
  it('should display duplicate SKU error when updating a product', () => {
    component.product = mockProduct;

    productService.updateProduct.mockReturnValue(
      throwError(() => ({ status: 409 }))
    );

    component.productForm.setValue({
      productName: 'Dell Laptop',
      description: 'Business laptop',
      sku: 'LAP001',
      price: 55000,
      stockQuantity: 15,
      categoryId: 1,
      isActive: true
    });

    component.onSubmit();

    expect(productService.updateProduct).toHaveBeenCalled();
    expect(component.errorMessage).toBe(
      'A product with this SKU already exists.'
    );
    expect(component.isSubmitting).toBe(false);
  });

  // Test 27: Display API-provided error message
  it('should display the API error message when saving fails', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => {});

    productService.createProduct.mockReturnValue(
      throwError(() => ({
        status: 500,
        error: {
          message: 'Category does not exist.'
        }
      }))
    );

    component.productForm.setValue({
      productName: 'Books',
      description: '',
      sku: 'BOOK001',
      price: 500,
      stockQuantity: 10,
      categoryId: 1,
      isActive: true
    });

    component.onSubmit();

    expect(component.errorMessage).toBe(
      'Category does not exist.'
    );

    expect(component.isSubmitting).toBe(false);

    consoleError.mockRestore();
  });

});

