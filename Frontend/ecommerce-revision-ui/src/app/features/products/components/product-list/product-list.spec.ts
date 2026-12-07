
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { ProductList } from './product-list';
import { ProductService } from '../../services/product';
import { CategoryService } from '../../../categories/services/category';

import { Product } from '../../models/product.model';
import { Category } from '../../../categories/models/category.model';

describe('ProductList', () => {

  let component: ProductList;
  let fixture: ComponentFixture<ProductList>;

  let productService: {
    getAllProducts: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
  };

  let categoryService: {
    getAllCategories: ReturnType<typeof vi.fn>;
  };

  const mockProducts: Product[] = [
    {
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
    },
    {
      productId: 2,
      productName: 'Wireless Mouse',
      description: 'Wireless optical mouse',
      sku: 'MOU001',
      price: 799,
      stockQuantity: 0,
      categoryId: 1,
      categoryName: 'Electronics',
      isActive: true,
      createdAt: '2026-12-07T10:00:00'
    },
    {
      productId: 3,
      productName: 'Cotton Shirt',
      description: 'Casual cotton shirt',
      sku: 'FAS001',
      price: 999,
      stockQuantity: 10,
      categoryId: 2,
      categoryName: 'Fashion',
      isActive: false,
      createdAt: '2026-12-07T10:00:00'
    }
  ];

  const mockCategories: Category[] = [
    {
      categoryId: 1,
      categoryName: 'Electronics',
      description: 'Electronic products'
    },
    {
      categoryId: 2,
      categoryName: 'Fashion',
      description: 'Fashion products'
    }
  ];

  beforeEach(async () => {

    productService = {
      getAllProducts: vi.fn(),
      deleteProduct: vi.fn()
    };

    categoryService = {
      getAllCategories: vi.fn()
    };

    productService.getAllProducts.mockReturnValue(
      of(mockProducts)
    );

    categoryService.getAllCategories.mockReturnValue(
      of(mockCategories)
    );

    await TestBed.configureTestingModule({
      imports: [ProductList],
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

    fixture = TestBed.createComponent(ProductList);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // Test 1: Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // Test 2: Load products
  it('should load products when component initializes', () => {
    expect(productService.getAllProducts).toHaveBeenCalled();
    expect(component.products).toEqual(mockProducts);
  });

  // Test 3: Load categories
  it('should load categories when component initializes', () => {
    expect(categoryService.getAllCategories).toHaveBeenCalled();
    expect(component.categories).toEqual(mockCategories);
  });

  // Test 4: Display products
  it('should display product names in the template', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Dell Laptop');
    expect(compiled.textContent).toContain('Wireless Mouse');
    expect(compiled.textContent).toContain('Cotton Shirt');
  });

  // Test 5: Search products by name
  it('should filter products by product name', () => {
    component.searchTerm = 'Dell';

    expect(component.filteredProducts.length).toBe(1);
    expect(component.filteredProducts[0].productName).toBe('Dell Laptop');
  });

  // Test 6: Search products by SKU
  it('should filter products by SKU', () => {
    component.searchTerm = 'MOU001';

    expect(component.filteredProducts.length).toBe(1);
    expect(component.filteredProducts[0].productName).toBe('Wireless Mouse');
  });

  // Test 7: Filter products by category
  it('should filter products by selected category', () => {
    component.selectedCategoryId = 2;

    expect(component.filteredProducts.length).toBe(1);
    expect(component.filteredProducts[0].categoryName).toBe('Fashion');
  });

  // Test 8: Open Add Product form
  it('should open the form for adding a product', () => {
    component.openProductForm();

    expect(component.showProductForm).toBe(true);
    expect(component.selectedProduct).toBeNull();
  });

  // Test 9: Open Edit Product form
  it('should open the form for editing a product', () => {
    const product = mockProducts[0];

    component.editProduct(product);

    expect(component.showProductForm).toBe(true);
    expect(component.selectedProduct).toEqual(product);
  });

  // Test 10: Active product count
  it('should return the correct active product count', () => {
    expect(component.getActiveProductCount()).toBe(2);
  });

  // Test 11: Out of stock count
  it('should return the correct out of stock count', () => {
    expect(component.getOutOfStockCount()).toBe(1);
  });

  // Test 12: Delete product successfully
  it('should remove a product after successful deletion', () => {

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    productService.deleteProduct.mockReturnValue(of(void 0));

    component.deleteProduct(mockProducts[0]);

    expect(productService.deleteProduct).toHaveBeenCalledWith(1);

    expect(component.products).toEqual([
      mockProducts[1],
      mockProducts[2]
    ]);
  });

  // Test 13: Keep products unchanged when deletion fails
  it('should keep products unchanged when deletion fails', () => {

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    productService.deleteProduct.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Unable to delete product.'
        }
      }))
    );

    component.deleteProduct(mockProducts[0]);

    expect(component.products).toEqual(mockProducts);
    expect(component.errorMessage).toBe('Unable to delete product.');
  });

});
