
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, of, throwError } from 'rxjs';

import { ProductList } from './product-list';

import { ProductService } from '../../services/product';
import { CategoryService } from '../../../categories/services/category';
import { AuthService } from '../../../auth/services/auth.service';
import { CartService } from '../../../cart/services/cart';

import { Product } from '../../models/product.model';
import { Category } from '../../../categories/models/category.model';

describe('ProductList', () => {

  let component: ProductList;
  let fixture: ComponentFixture<ProductList>;

  let productService: {
    searchProducts: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
  };

  let categoryService: {
    getAllCategories: ReturnType<typeof vi.fn>;
  };

  let authService: {
    hasRole: ReturnType<typeof vi.fn>;
  };

  let cartService: {
    addToCart: ReturnType<typeof vi.fn>;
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

  const mockProductResponse = {
    products: mockProducts,
    pageNumber: 1,
    pageSize: 10,
    totalRecords: 3,
    totalPages: 1,
    hasPreviousPage: false,
    hasNextPage: false
  };

  beforeEach(async () => {

    productService = {
      searchProducts: vi.fn(),
      deleteProduct: vi.fn()
    };

    categoryService = {
      getAllCategories: vi.fn()
    };

    authService = {
      hasRole: vi.fn().mockReturnValue(false)
    };

    cartService = {
      addToCart: vi.fn()
    };

    productService.searchProducts.mockReturnValue(
      of(mockProductResponse)
    );

    categoryService.getAllCategories.mockReturnValue(
      of(mockCategories)
    );

    cartService.addToCart.mockReturnValue(
      of({})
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
        },
        {
          provide: AuthService,
          useValue: authService
        },
        {
          provide: CartService,
          useValue: cartService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(ProductList);
    component = fixture.componentInstance;

    fixture.detectChanges();
  });

  // 1. Component creation
  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  // 2. Load products
  it('should load products when component initializes', () => {
    expect(productService.searchProducts).toHaveBeenCalled();
    expect(component.products).toEqual(mockProducts);
  });

  // 3. Load categories
  it('should load categories when component initializes', () => {
    expect(categoryService.getAllCategories).toHaveBeenCalled();
    expect(component.categories).toEqual(mockCategories);
  });

  // 4. Display products
  it('should display product names in the template', () => {
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Dell Laptop');
    expect(compiled.textContent).toContain('Wireless Mouse');
    expect(compiled.textContent).toContain('Cotton Shirt');
  });

  // 5. Search products by name
  it('should send the search term when searching products', () => {
    component.searchTerm = 'Dell';
    component.onSearchChange();

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        searchTerm: 'Dell',
        pageNumber: 1
      })
    );
  });

  // 6. Search products by SKU
  it('should pass the SKU search term to the product service', () => {
    component.searchTerm = 'MOU001';
    component.loadProducts();

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        searchTerm: 'MOU001'
      })
    );
  });

  // 7. Filter products by category
  it('should pass the selected category to the product service', () => {
    component.selectedCategoryId = 2;
    component.onCategoryChange();

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        categoryId: 2,
        pageNumber: 1
      })
    );
  });

  // 8. Filter products by price
  it('should pass the minimum and maximum price filters', () => {
    component.minPrice = 500;
    component.maxPrice = 2000;
    component.onPriceFilterChange();

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        minPrice: 500,
        maxPrice: 2000
      })
    );
  });

  // 9. Sort products
  it('should pass the selected sorting options', () => {
    component.sortBy = 'price';
    component.sortOrder = 'desc';
    component.onSortChange();

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        sortBy: 'price',
        sortOrder: 'desc'
      })
    );
  });

  // 10. Pagination
  it('should load the selected page', () => {
    component.totalPages = 3;

    productService.searchProducts.mockReturnValue(
      of({
        ...mockProductResponse,
        pageNumber: 2
      })
    );

    component.goToPage(2);

    expect(component.pageNumber).toBe(2);

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        pageNumber: 2
      })
    );
  });

  // 11. Prevent invalid pagination
  it('should not load an invalid page', () => {
    component.totalPages = 3;

    const previousCallCount =
      productService.searchProducts.mock.calls.length;

    component.goToPage(4);

    expect(productService.searchProducts).toHaveBeenCalledTimes(
      previousCallCount
    );
  });

  // 12. Active product count
  it('should return the correct active product count', () => {
    expect(component.getActiveProductCount()).toBe(2);
  });

  // 13. Out of stock count
  it('should return the correct out of stock count', () => {
    expect(component.getOutOfStockCount()).toBe(1);
  });

  // 14. Admin role
  it('should identify an Admin user', () => {
    authService.hasRole.mockReturnValue(true);
    expect(component.isAdmin).toBe(true);
  });

  // 15. Customer role
  it('should identify a Customer user', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );
    expect(component.isCustomer).toBe(true);
  });

  // 16. Open Add Product form as Admin
  it('should open the product form for an Admin', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    component.openProductForm();

    expect(component.showProductForm).toBe(true);
    expect(component.selectedProduct).toBeNull();
  });

  // 17. Prevent Customer from opening Add Product form
  it('should not open the product form for a Customer', () => {
    authService.hasRole.mockReturnValue(false);
    component.openProductForm();

    expect(component.showProductForm).toBe(false);
  });

  // 18. Edit product as Admin
  it('should allow an Admin to edit a product', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    component.editProduct(mockProducts[0]);

    expect(component.showProductForm).toBe(true);
    expect(component.selectedProduct).toEqual(mockProducts[0]);
  });

  // 19. Prevent Customer from editing products
  it('should not allow a Customer to edit a product', () => {
    authService.hasRole.mockReturnValue(false);
    component.editProduct(mockProducts[0]);

    expect(component.showProductForm).toBe(false);
    expect(component.selectedProduct).toBeNull();
  });

  // 20. Close product form
  it('should close the product form', () => {
    component.showProductForm = true;
    component.selectedProduct = mockProducts[0];

    component.closeProductForm();

    expect(component.showProductForm).toBe(false);
    expect(component.selectedProduct).toBeNull();
  });

  // 21. Refresh products after saving
  it('should reload products after a product is saved', () => {
    component.showProductForm = true;

    const previousCallCount =
      productService.searchProducts.mock.calls.length;

    component.onProductSaved();

    expect(component.showProductForm).toBe(false);

    expect(productService.searchProducts).toHaveBeenCalledTimes(
      previousCallCount + 1
    );
  });

  // 22. Delete product successfully as Admin
  it('should reload products after successful deletion by Admin', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);

    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    productService.deleteProduct.mockReturnValue(of(void 0));

    const previousCallCount =
      productService.searchProducts.mock.calls.length;

    component.deleteProduct(mockProducts[0]);

    expect(productService.deleteProduct).toHaveBeenCalledWith(1);

    expect(productService.searchProducts).toHaveBeenCalledTimes(
      previousCallCount + 1
    );
  });

  // 23. Handle product deletion error
  it('should display an error when product deletion fails', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);

    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    productService.deleteProduct.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Unable to delete product.'
        }
      }))
    );

    component.deleteProduct(mockProducts[0]);

    expect(component.errorMessage).toBe('Unable to delete product.');
  });

  // 24. Prevent Customer from deleting products
  it('should not allow a Customer to delete products', () => {
    authService.hasRole.mockReturnValue(false);
    component.deleteProduct(mockProducts[0]);

    expect(productService.deleteProduct).not.toHaveBeenCalled();
  });

  // 25. Add product to cart successfully
  it('should add a product to the cart for a Customer', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    component.addToCart(mockProducts[0]);

    expect(cartService.addToCart).toHaveBeenCalledWith({
      productId: 1,
      quantity: 1
    });

    expect(component.successMessage).toBe(
      'Dell Laptop added to your cart successfully.'
    );

    expect(component.isAddingToCart).toBe(false);
  });

  // 26. Handle Add to Cart error
  it('should display an error when adding a product to cart fails', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    cartService.addToCart.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Insufficient stock'
        }
      }))
    );

    component.addToCart(mockProducts[0]);

    expect(component.errorMessage).toBe('Insufficient stock');
    expect(component.isAddingToCart).toBe(false);
  });

  // 27. Prevent Admin from adding products to cart
  it('should not allow an Admin to add products to cart', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    component.addToCart(mockProducts[0]);

    expect(cartService.addToCart).not.toHaveBeenCalled();
  });

  // 28. Prevent adding out-of-stock products
  it('should not add an out-of-stock product to cart', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    component.addToCart(mockProducts[1]);

    expect(cartService.addToCart).not.toHaveBeenCalled();
  });

  // 29. Prevent adding while another request is in progress
  it('should not add another product while adding to cart', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    component.isAddingToCart = true;
    component.addToCart(mockProducts[0]);

    expect(cartService.addToCart).not.toHaveBeenCalled();
  });

  // 30. Reset messages before adding to cart
  it('should clear previous messages before adding a product', () => {
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    let completeRequest: (() => void) | undefined;

    cartService.addToCart.mockReturnValue(
      new Observable(() => {
        completeRequest = () => {};
      })
    );

    component.errorMessage = 'Previous error';
    component.successMessage = 'Previous success';

    component.addToCart(mockProducts[0]);

    expect(component.errorMessage).toBe('');
    expect(component.successMessage).toBe('');
    expect(component.isAddingToCart).toBe(true);

    completeRequest?.();
  });

  // 31. Handle product loading error
  it('should display an error when loading products fails', () => {
    productService.searchProducts.mockReturnValue(
      throwError(() => new Error('Server error'))
    );

    component.loadProducts();

    expect(component.errorMessage).toBe(
      'Unable to load products. Please try again.'
    );

    expect(component.isLoading).toBe(false);
  });

  // 32. Pass undefined for optional filters
  it('should pass undefined for category and price filters when not selected', () => {
    component.selectedCategoryId = 0;
    component.minPrice = null;
    component.maxPrice = null;

    component.loadProducts();

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        categoryId: undefined,
        minPrice: undefined,
        maxPrice: undefined
      })
    );
  });

  // 33. Update pagination details from API response
  it('should update pagination details after loading products', () => {
    productService.searchProducts.mockReturnValue(
      of({
        ...mockProductResponse,
        pageNumber: 2,
        pageSize: 5,
        totalRecords: 15,
        totalPages: 3,
        hasPreviousPage: true,
        hasNextPage: true
      })
    );

    component.loadProducts();

    expect(component.pageNumber).toBe(2);
    expect(component.pageSize).toBe(5);
    expect(component.totalRecords).toBe(15);
    expect(component.totalPages).toBe(3);
    expect(component.hasPreviousPage).toBe(true);
    expect(component.hasNextPage).toBe(true);
  });

  // 34. Handle category loading error
  it('should handle category loading failure', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => {});

    categoryService.getAllCategories.mockReturnValue(
      throwError(() => new Error('Category server error'))
    );

    component.loadCategories();

    expect(component.categories).toEqual(mockCategories);
    expect(consoleError).toHaveBeenCalled();

    consoleError.mockRestore();
  });

  // 35. Prevent navigation to page zero
  it('should not load page zero', () => {
    const previousCallCount =
      productService.searchProducts.mock.calls.length;

    component.goToPage(0);

    expect(productService.searchProducts).toHaveBeenCalledTimes(
      previousCallCount
    );
  });

  // 36. Prevent navigation beyond the last page
  it('should not load a page beyond the total pages', () => {
    component.totalPages = 3;

    const previousCallCount =
      productService.searchProducts.mock.calls.length;

    component.goToPage(4);

    expect(productService.searchProducts).toHaveBeenCalledTimes(
      previousCallCount
    );
  });

  // 37. Reset page number when page size changes
  it('should reset to the first page when page size changes', () => {
    component.pageNumber = 3;
    component.pageSize = 20;

    component.onPageSizeChange();

    expect(component.pageNumber).toBe(1);

    expect(productService.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        pageNumber: 1,
        pageSize: 20
      })
    );
  });

  // 38. Return zero active products when no products are active
  it('should return zero when there are no active products', () => {
    component.products = [
      { ...mockProducts[0], isActive: false },
      { ...mockProducts[1], isActive: false }
    ];

    expect(component.getActiveProductCount()).toBe(0);
  });

  // 39. Return zero out-of-stock products
  it('should return zero when all products have stock', () => {
    component.products = [
      { ...mockProducts[0], stockQuantity: 5 },
      { ...mockProducts[1], stockQuantity: 10 }
    ];

    expect(component.getOutOfStockCount()).toBe(0);
  });

  // 40. Prevent deletion when confirmation is cancelled
  it('should not delete a product when confirmation is cancelled', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false);

    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    component.deleteProduct(mockProducts[0]);

    expect(productService.deleteProduct).not.toHaveBeenCalled();
  });

  // 41. Display fallback message when deletion error has no message
  it('should display a fallback error when product deletion fails without an API message', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => {});

    vi.spyOn(window, 'confirm').mockReturnValue(true);

    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    productService.deleteProduct.mockReturnValue(
      throwError(() => ({ error: {} }))
    );

    component.deleteProduct(mockProducts[0]);

    expect(component.errorMessage).toBe(
      'Unable to delete product. Please try again.'
    );

    consoleError.mockRestore();
  });

  // 42. Display fallback message when adding to cart fails
  it('should display a fallback error when cart API error has no message', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => {});

    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    cartService.addToCart.mockReturnValue(
      throwError(() => ({ error: {} }))
    );

    component.addToCart(mockProducts[0]);

    expect(component.errorMessage).toBe(
      'Unable to add this product to your cart. Please try again.'
    );

    expect(component.isAddingToCart).toBe(false);

    consoleError.mockRestore();
  });

  // 43. Clear previous error when loading products
  it('should clear the previous error before loading products', () => {
    component.errorMessage = 'Previous loading error';

    component.loadProducts();

    expect(component.errorMessage).toBe('');
    expect(component.products).toEqual(mockProducts);
    expect(component.isLoading).toBe(false);
  });

  // 44. Do not add products when user has no Customer role
  it('should not add a product when the user has no Customer role', () => {
    authService.hasRole.mockReturnValue(false);

    component.addToCart(mockProducts[0]);

    expect(cartService.addToCart).not.toHaveBeenCalled();
  });

});
