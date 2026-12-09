
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import { ProductService } from './product';

import {
  Product,
  CreateProduct,
  UpdateProduct,
  ProductSearchRequest,
  ProductPagedResponse
} from '../models/product.model';

import { environment } from '../../../../environments/environment';

describe('ProductService', () => {

  let service: ProductService;
  let httpMock: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/products`;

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

  const mockProducts: Product[] = [
    mockProduct,
    {
      productId: 2,
      productName: 'Wireless Mouse',
      description: 'Wireless optical mouse',
      sku: 'MOU001',
      price: 799,
      stockQuantity: 40,
      categoryId: 1,
      categoryName: 'Electronics',
      isActive: true,
      createdAt: '2026-12-07T10:00:00'
    }
  ];

  const mockPagedResponse: ProductPagedResponse = {
    products: mockProducts,
    pageNumber: 1,
    pageSize: 10,
    totalRecords: 2,
    totalPages: 1,
    hasPreviousPage: false,
    hasNextPage: false
  };

  beforeEach(() => {

    TestBed.configureTestingModule({
      providers: [
        ProductService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);

  });

  afterEach(() => {
    httpMock.verify();
  });

  // 1. Service creation
  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // 2. Get all products
  it('should retrieve all products', () => {

    service.getAllProducts().subscribe(products => {
      expect(products).toEqual(mockProducts);
      expect(products.length).toBe(2);
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush(mockProducts);
  });

  // 3. Get product by ID
  it('should retrieve a product by ID', () => {

    service.getProductById(1).subscribe(product => {
      expect(product).toEqual(mockProduct);
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('GET');

    request.flush(mockProduct);
  });

  // 4. Create product
  it('should create a new product', () => {

    const newProduct: CreateProduct = {
      productName: 'Wireless Mouse',
      description: 'Wireless optical mouse',
      sku: 'MOU001',
      price: 799,
      stockQuantity: 40,
      categoryId: 1
    };

    service.createProduct(newProduct).subscribe(product => {
      expect(product.productName).toBe('Wireless Mouse');
      expect(product.productId).toBe(2);
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(newProduct);

    request.flush({
      ...mockProducts[1]
    });
  });

  // 5. Update product
  it('should update an existing product', () => {

    const updatedProduct: UpdateProduct = {
      productName: 'Updated Dell Laptop',
      description: 'Updated business laptop',
      sku: 'LAP001',
      price: 60000,
      stockQuantity: 20,
      categoryId: 1,
      isActive: true
    };

    service.updateProduct(1, updatedProduct).subscribe(product => {
      expect(product.productName).toBe('Updated Dell Laptop');
      expect(product.price).toBe(60000);
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(updatedProduct);

    request.flush({
      ...mockProduct,
      ...updatedProduct
    });
  });

  // 6. Delete product
  it('should delete a product', () => {

    service.deleteProduct(1).subscribe(response => {
      expect(response).toBeNull();
    });

    const request = httpMock.expectOne(`${apiUrl}/1`);

    expect(request.request.method).toBe('DELETE');

    request.flush(null);
  });

  // 7. Search products by search term
  it('should search products using a search term', () => {

    const searchRequest: ProductSearchRequest = {
      searchTerm: 'Dell',
      pageNumber: 1,
      pageSize: 10
    };

    service.searchProducts(searchRequest).subscribe(response => {
      expect(response).toEqual(mockPagedResponse);
    });

    const request = httpMock.expectOne(
      request =>
        request.url === `${apiUrl}/search` &&
        request.params.get('searchTerm') === 'Dell'
    );

    expect(request.request.method).toBe('GET');

    request.flush(mockPagedResponse);
  });

  // 8. Trim search term
  it('should trim whitespace from the search term', () => {

    const searchRequest: ProductSearchRequest = {
      searchTerm: '  Dell  ',
      pageNumber: 1,
      pageSize: 10
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.get('searchTerm')).toBe('Dell');

    request.flush(mockPagedResponse);
  });

  // 9. Search by category
  it('should filter products by category ID', () => {

    const searchRequest: ProductSearchRequest = {
      categoryId: 2,
      pageNumber: 1,
      pageSize: 10
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.get('categoryId')).toBe('2');

    request.flush(mockPagedResponse);
  });

  // 10. Filter by minimum price
  it('should filter products by minimum price', () => {

    const searchRequest: ProductSearchRequest = {
      minPrice: 500,
      pageNumber: 1,
      pageSize: 10
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.get('minPrice')).toBe('500');

    request.flush(mockPagedResponse);
  });

  // 11. Filter by maximum price
  it('should filter products by maximum price', () => {

    const searchRequest: ProductSearchRequest = {
      maxPrice: 5000,
      pageNumber: 1,
      pageSize: 10
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.get('maxPrice')).toBe('5000');

    request.flush(mockPagedResponse);
  });

  // 12. Sort products
  it('should sort products by price in descending order', () => {

    const searchRequest: ProductSearchRequest = {
      sortBy: 'price',
      sortOrder: 'desc',
      pageNumber: 1,
      pageSize: 10
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.get('sortBy')).toBe('price');
    expect(request.request.params.get('sortOrder')).toBe('desc');

    request.flush(mockPagedResponse);
  });

  // 13. Pagination
  it('should send page number and page size', () => {

    const searchRequest: ProductSearchRequest = {
      pageNumber: 2,
      pageSize: 5
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.get('pageNumber')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('5');

    request.flush({
      ...mockPagedResponse,
      pageNumber: 2,
      pageSize: 5
    });
  });

  // 14. Combined search filters
  it('should send all search filters together', () => {

    const searchRequest: ProductSearchRequest = {
      searchTerm: 'Laptop',
      categoryId: 1,
      minPrice: 10000,
      maxPrice: 80000,
      sortBy: 'price',
      sortOrder: 'asc',
      pageNumber: 2,
      pageSize: 5
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.get('searchTerm')).toBe('Laptop');
    expect(request.request.params.get('categoryId')).toBe('1');
    expect(request.request.params.get('minPrice')).toBe('10000');
    expect(request.request.params.get('maxPrice')).toBe('80000');
    expect(request.request.params.get('sortBy')).toBe('price');
    expect(request.request.params.get('sortOrder')).toBe('asc');
    expect(request.request.params.get('pageNumber')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('5');

    request.flush(mockPagedResponse);
  });

  // 15. Ignore empty search term
  it('should not send an empty search term', () => {

    const searchRequest: ProductSearchRequest = {
      searchTerm: '   ',
      pageNumber: 1,
      pageSize: 10
    };

    service.searchProducts(searchRequest).subscribe();

    const request = httpMock.expectOne(
      request => request.url === `${apiUrl}/search`
    );

    expect(request.request.params.has('searchTerm')).toBe(false);

    request.flush(mockPagedResponse);
  });

  // 16. Handle product API error
  it('should return an error when the product API fails', () => {

    let receivedError = false;

    service.getAllProducts().subscribe({
      next: () => {
        throw new Error('Expected an API error');
      },
      error: error => {
        receivedError = true;
        expect(error.status).toBe(500);
      }
    });

    const request = httpMock.expectOne(apiUrl);

    request.flush(
      { message: 'Internal Server Error' },
      {
        status: 500,
        statusText: 'Server Error'
      }
    );

    expect(receivedError).toBe(true);
  });

});
