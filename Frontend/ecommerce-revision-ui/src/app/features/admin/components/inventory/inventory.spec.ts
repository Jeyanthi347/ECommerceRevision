
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { InventoryComponent } from './inventory';

import { InventoryService } from '../../services/inventory.service';
import { Inventory } from '../../models/inventory.model';

describe('InventoryComponent', () => {

  let component: InventoryComponent;
  let fixture: ComponentFixture<InventoryComponent>;

  let inventoryService: {
    getAll: ReturnType<typeof vi.fn>;
    adjustStock: ReturnType<typeof vi.fn>;
  };

  const mockInventory: Inventory[] = [
    {
      inventoryId: 1,
      productId: 2,
      productName: 'Dell Inspiron Laptop',
      sku: 'LAP001',
      availableStock: 15,
      reorderLevel: 5,
      lastUpdated: '2026-12-11T10:00:00',
      isLowStock: false,
      isOutOfStock: false
    },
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

  beforeEach(async () => {

    inventoryService = {
      getAll: vi.fn().mockReturnValue(of(mockInventory)),
      adjustStock: vi.fn().mockReturnValue(of(mockInventory[0]))
    };

    await TestBed.configureTestingModule({
      imports: [InventoryComponent],
      providers: [
        {
          provide: InventoryService,
          useValue: inventoryService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(InventoryComponent);
    component = fixture.componentInstance;

    fixture.detectChanges();

  });

  // 1. Component creation
  it('should create the inventory component', () => {
    expect(component).toBeTruthy();
  });

  // 2. Load inventory during initialization
  it('should load inventory when the component initializes', () => {

    expect(inventoryService.getAll).toHaveBeenCalled();
    expect(component.inventory()).toEqual(mockInventory);

  });

  // 3. Display product names
  it('should display inventory product names', () => {

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Dell Inspiron Laptop');
    expect(compiled.textContent).toContain('Wireless Mouse');
    expect(compiled.textContent).toContain('Keyboard');

  });

  // 4. Calculate total products
  it('should calculate the total number of products', () => {
    expect(component.totalProducts()).toBe(3);
  });

  // 5. Calculate total available stock
  it('should calculate total available stock', () => {
    expect(component.totalAvailableStock()).toBe(18);
  });

  // 6. Calculate low-stock count
  it('should calculate the low-stock product count', () => {
    expect(component.lowStockCount()).toBe(1);
  });

  // 7. Calculate out-of-stock count
  it('should calculate the out-of-stock product count', () => {
    expect(component.outOfStockCount()).toBe(1);
  });

  // 8. Filter low-stock products
  it('should display only low-stock products', () => {

    component.changeView('low');

    expect(component.filteredInventory()).toEqual([
      mockInventory[1]
    ]);

  });

  // 9. Filter out-of-stock products
  it('should display only out-of-stock products', () => {

    component.changeView('out');

    expect(component.filteredInventory()).toEqual([
      mockInventory[2]
    ]);

  });

  // 10. Display all products
  it('should display all products when the all filter is selected', () => {

    component.changeView('low');
    component.changeView('all');

    expect(component.filteredInventory()).toEqual(mockInventory);

  });

  // 11. Reject zero quantity
  it('should reject a zero stock adjustment', () => {

    component.adjustmentForm.setValue({
      productId: 2,
      quantity: 0,
      reason: 'Invalid adjustment'
    });

    component.adjustStock();

    expect(component.adjustmentForm.invalid).toBe(true);
    expect(inventoryService.adjustStock).not.toHaveBeenCalled();

  });

  // 12. Reject an invalid product selection
  it('should reject a stock adjustment without a product', () => {

    component.adjustmentForm.setValue({
      productId: 0,
      quantity: 5,
      reason: ''
    });

    component.adjustStock();

    expect(component.adjustmentForm.invalid).toBe(true);
    expect(inventoryService.adjustStock).not.toHaveBeenCalled();

  });

  // 13. Increase stock successfully
  it('should increase stock using a positive quantity', () => {

    component.adjustmentForm.setValue({
      productId: 2,
      quantity: 5,
      reason: 'New stock received'
    });

    component.adjustStock();

    expect(inventoryService.adjustStock).toHaveBeenCalledWith(
      2,
      {
        quantity: 5,
        reason: 'New stock received'
      }
    );

    expect(component.successMessage()).toContain(
      'Dell Inspiron Laptop'
    );

  });

  // 14. Decrease stock successfully
  it('should decrease stock using a negative quantity', () => {

    component.adjustmentForm.setValue({
      productId: 2,
      quantity: -3,
      reason: 'Damaged stock'
    });

    component.adjustStock();

    expect(inventoryService.adjustStock).toHaveBeenCalledWith(
      2,
      {
        quantity: -3,
        reason: 'Damaged stock'
      }
    );

  });

  // 15. Handle stock adjustment API error
  it('should display an error when stock adjustment fails', () => {

    inventoryService.adjustStock.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Insufficient stock.'
        }
      }))
    );

    component.adjustmentForm.setValue({
      productId: 2,
      quantity: -100,
      reason: 'Invalid adjustment'
    });

    component.adjustStock();

    expect(component.errorMessage()).toBe('Insufficient stock.');
    expect(component.saving()).toBe(false);

  });

});
