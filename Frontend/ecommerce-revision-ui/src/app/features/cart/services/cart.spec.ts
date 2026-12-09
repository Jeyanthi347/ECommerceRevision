
import { TestBed } from '@angular/core/testing';
import {
  HttpClientTestingModule,
  HttpTestingController
} from '@angular/common/http/testing';

import { CartService } from './cart';
import {
  Cart,
  AddToCart,
  UpdateCartItem
} from '../models/cart.model';

import { environment } from '../../../../environments/environment';

describe('CartService', () => {

  let service: CartService;
  let httpMock: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/cart`;

  const mockCart: Cart = {
    cartId: 1,
    items: [
      {
        cartItemId: 1,
        productId: 2,
        productName: 'Dell Inspiron Laptop',
        sku: 'LAP001',
        unitPrice: 55000,
        quantity: 2,
        subTotal: 110000
      }
    ],
    totalItems: 2,
    totalAmount: 110000
  };

  const emptyCart: Cart = {
    cartId: 1,
    items: [],
    totalItems: 0,
    totalAmount: 0
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [CartService]
    });

    service = TestBed.inject(CartService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  // 1. Service creation
  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // 2. Get customer cart
  it('should retrieve the customer cart', () => {
    service.getCart().subscribe(response => {
      expect(response).toEqual(mockCart);
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush(mockCart);
  });

  // 3. Get empty cart
  it('should retrieve an empty cart when the customer has no items', () => {
    service.getCart().subscribe(response => {
      expect(response).toEqual(emptyCart);
      expect(response.items.length).toBe(0);
      expect(response.totalItems).toBe(0);
      expect(response.totalAmount).toBe(0);
    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush(emptyCart);
  });

  // 4. Add product to cart
  it('should add a product to the cart', () => {
    const addData: AddToCart = {
      productId: 2,
      quantity: 2
    };

    service.addToCart(addData).subscribe(response => {
      expect(response).toEqual(mockCart);
    });

    const request = httpMock.expectOne(`${apiUrl}/items`);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(addData);

    request.flush(mockCart);
  });

  // 5. Add another product to cart
  it('should send the correct product details when adding another product', () => {
    const addData: AddToCart = {
      productId: 3,
      quantity: 1
    };

    service.addToCart(addData).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/items`);

    expect(request.request.method).toBe('POST');
    expect(request.request.body.productId).toBe(3);
    expect(request.request.body.quantity).toBe(1);

    request.flush(mockCart);
  });

  // 6. Update cart item quantity
  it('should update the cart item quantity', () => {
    const updateData: UpdateCartItem = {
      quantity: 3
    };

    service.updateCartItem(2, updateData).subscribe(response => {
      expect(response).toEqual(mockCart);
    });

    const request = httpMock.expectOne(`${apiUrl}/items/2`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(updateData);

    request.flush(mockCart);
  });

  // 7. Remove cart item
  it('should remove a product from the cart', () => {
    service.removeCartItem(2).subscribe(response => {
      expect(response).toEqual(emptyCart);
      expect(response.items.length).toBe(0);
    });

    const request = httpMock.expectOne(`${apiUrl}/items/2`);

    expect(request.request.method).toBe('DELETE');

    request.flush(emptyCart);
  });

  // 8. Handle get cart API error
  it('should return an error when retrieving the cart fails', () => {
    let errorResponse: string | undefined;

    service.getCart().subscribe({
      next: () => {
        throw new Error('Expected an API error');
      },
      error: error => {
        errorResponse = error.statusText;
      }
    });

    const request = httpMock.expectOne(apiUrl);

    request.flush('Server error', {
      status: 500,
      statusText: 'Server Error'
    });

    expect(errorResponse).toBe('Server Error');
  });

  // 9. Handle add to cart API error
  it('should return an error when adding a product fails', () => {
    let errorStatus = 0;

    service.addToCart({
      productId: 2,
      quantity: 2
    }).subscribe({
      next: () => {
        throw new Error('Expected an API error');
      },
      error: error => {
        errorStatus = error.status;
      }
    });

    const request = httpMock.expectOne(`${apiUrl}/items`);

    request.flush(
      { message: 'Insufficient stock' },
      {
        status: 400,
        statusText: 'Bad Request'
      }
    );

    expect(errorStatus).toBe(400);
  });

  // 10. Handle update cart API error
  it('should return an error when updating cart quantity fails', () => {
    let errorStatus = 0;

    service.updateCartItem(2, { quantity: 5 }).subscribe({
      next: () => {
        throw new Error('Expected an API error');
      },
      error: error => {
        errorStatus = error.status;
      }
    });

    const request = httpMock.expectOne(`${apiUrl}/items/2`);

    request.flush(
      { message: 'Quantity exceeds available stock' },
      {
        status: 400,
        statusText: 'Bad Request'
      }
    );

    expect(errorStatus).toBe(400);
  });

  // 11. Handle remove cart API error
  it('should return an error when removing a cart item fails', () => {
    let errorStatus = 0;

    service.removeCartItem(2).subscribe({
      next: () => {
        throw new Error('Expected an API error');
      },
      error: error => {
        errorStatus = error.status;
      }
    });

    const request = httpMock.expectOne(`${apiUrl}/items/2`);

    request.flush(
      { message: 'Cart item not found' },
      {
        status: 404,
        statusText: 'Not Found'
      }
    );

    expect(errorStatus).toBe(404);
  });

});
