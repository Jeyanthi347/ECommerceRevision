
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';

import { InventoryService } from './inventory.service';

import {
  Inventory,
  StockAdjustmentRequest
} from '../models/inventory.model';

import { environment } from '../../../../environments/environment';

describe('InventoryService', () => {

  let service: InventoryService;
  let httpMock: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/inventory`;

  const mockInventory: Inventory = {
    inventoryId: 1,
    productId: 2,
    productName: 'Dell Inspiron Laptop',
    sku: 'LAP001',
    availableStock: 15,
    reorderLevel: 5,
    lastUpdated: '2026-12-11T10:00:00',
    isLowStock: false,
    isOutOfStock: false
  };

  const mockInventories: Inventory[] = [
    mockInventory,
    {
      inventoryId: 2,
      productId: 3,
      productName: 'Wireless Mouse',
      sku: 'MOU001',
      availableStock: 3,
      reorderLevel: 5,
      lastUpdated: '2026-12-11T10:00:00',
      isLowStock: true,
      isOutOfStock: false
    },
    {
      inventoryId: 3,
      productId: 4,
      productName: 'Keyboard',
      sku: 'KEY001',
      availableStock: 0,
      reorderLevel: 5,
      lastUpdated: '2026-12-11T10:00:00',
      isLowStock: false,
      isOutOfStock: true
    }
  ];

  beforeEach(() => {

    TestBed.configureTestingModule({
      providers: [
        InventoryService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(InventoryService);
    httpMock = TestBed.inject(HttpTestingController);

  });

  afterEach(() => {
    httpMock.verify();
  });

  // 1. Service creation
  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // 2. Get all inventory records
  it('should retrieve all inventory records', () => {

    service.getAll().subscribe(response => {

      expect(response).toEqual(mockInventories);
      expect(response.length).toBe(3);

    });

    const request = httpMock.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');

    request.flush(mockInventories);

  });

  // 3. Get inventory by ID
  it('should retrieve an inventory record by ID', () => {

    service.getById(1).subscribe(response => {
      expect(response).toEqual(mockInventory);
    });

    const request = httpMock.expectOne(
      `${apiUrl}/1`
    );

    expect(request.request.method).toBe('GET');

    request.flush(mockInventory);

  });

  // 4. Get low-stock products
  it('should retrieve low-stock inventory records', () => {

    service.getLowStock().subscribe(response => {

      expect(response).toEqual([
        mockInventories[1]
      ]);

      expect(response[0].isLowStock).toBe(true);

    });

    const request = httpMock.expectOne(
      `${apiUrl}/low-stock`
    );

    expect(request.request.method).toBe('GET');

    request.flush([
      mockInventories[1]
    ]);

  });

  // 5. Get out-of-stock products
  it('should retrieve out-of-stock inventory records', () => {

    service.getOutOfStock().subscribe(response => {

      expect(response).toEqual([
        mockInventories[2]
      ]);

      expect(response[0].isOutOfStock).toBe(true);

    });

    const request = httpMock.expectOne(
      `${apiUrl}/out-of-stock`
    );

    expect(request.request.method).toBe('GET');

    request.flush([
      mockInventories[2]
    ]);

  });

  // 6. Adjust product stock
  it('should send a stock adjustment request', () => {

    const adjustment: StockAdjustmentRequest = {
      quantity: 5,
      reason: 'New stock received'
    };

    const updatedInventory: Inventory = {
      ...mockInventory,
      availableStock: 20
    };

    service.adjustStock(2, adjustment).subscribe(response => {
      expect(response).toEqual(updatedInventory);
      expect(response.availableStock).toBe(20);
    });

    const request = httpMock.expectOne(
      `${apiUrl}/2/adjust-stock`
    );

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(adjustment);

    request.flush(updatedInventory);

  });

  // 7. Handle inventory API error
  it('should return an error when inventory retrieval fails', () => {

    let receivedError = false;

    service.getAll().subscribe({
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
      { message: 'Inventory API error' },
      {
        status: 500,
        statusText: 'Server Error'
      }
    );

    expect(receivedError).toBe(true);

  });

  // 8. Handle stock adjustment API error
  it('should return an error when stock adjustment fails', () => {

    const adjustment: StockAdjustmentRequest = {
      quantity: -100,
      reason: 'Insufficient stock test'
    };

    let receivedError = false;

    service.adjustStock(2, adjustment).subscribe({
      next: () => {
        throw new Error('Expected an API error');
      },
      error: error => {
        receivedError = true;
        expect(error.status).toBe(400);
      }
    });

    const request = httpMock.expectOne(
      `${apiUrl}/2/adjust-stock`
    );

    expect(request.request.method).toBe('PUT');

    request.flush(
      { message: 'Insufficient stock.' },
      {
        status: 400,
        statusText: 'Bad Request'
      }
    );

    expect(receivedError).toBe(true);

  });

});
