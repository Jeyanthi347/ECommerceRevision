
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { Dashboard } from './dashboard';

import { DashboardService } from '../../services/dashboard.service';
import { AuthService } from '../../../auth/services/auth.service';

import { DashboardSummary } from '../../models/dashboard.model';

describe('Dashboard', () => {

  let component: Dashboard;
  let fixture: ComponentFixture<Dashboard>;

  let dashboardService: {
    getSummary: ReturnType<typeof vi.fn>;
  };

  let authService: {
    getUser: ReturnType<typeof vi.fn>;
  };

  const mockSummary: DashboardSummary = {
    totalSales: 125000,
    totalOrders: 25,
    totalProducts: 40,
    totalCustomers: 15
  };

  beforeEach(async () => {

    dashboardService = {
      getSummary: vi.fn().mockReturnValue(of(mockSummary))
    };

    authService = {
      getUser: vi.fn().mockReturnValue({
        fullName: 'Admin User'
      })
    };

    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
        provideRouter([]),
        {
          provide: DashboardService,
          useValue: dashboardService
        },
        {
          provide: AuthService,
          useValue: authService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Dashboard);
    component = fixture.componentInstance;

    fixture.detectChanges();

  });

  // 1. Component creation
  it('should create the dashboard component', () => {
    expect(component).toBeTruthy();
  });

  // 2. Load dashboard summary
  it('should load dashboard summary during initialization', () => {
    expect(dashboardService.getSummary).toHaveBeenCalled();
    expect(component.summary()).toEqual(mockSummary);
  });

  // 3. Display summary values
  it('should display all dashboard statistics', () => {

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('25');
    expect(compiled.textContent).toContain('40');
    expect(compiled.textContent).toContain('15');

  });

  // 4. Display administrator name
  it('should display the administrator name', () => {

    expect(component.adminName).toBe('Admin User');

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Admin User');

  });

  // 5. Use default administrator name
  it('should use Admin when the user name is unavailable', () => {

    authService.getUser.mockReturnValue(null);

    expect(component.adminName).toBe('Admin');

  });

  // 6. Format total sales as Indian currency
  it('should format total sales as Indian currency', () => {

    expect(component.formattedSales()).toContain('₹');
    expect(component.formattedSales()).toContain('1,25,000');

  });

  // 7. Handle dashboard API error
  it('should display an error when dashboard loading fails', () => {

    dashboardService.getSummary.mockReturnValue(
      throwError(() => new Error('Server error'))
    );

    component.loadDashboardSummary();

    expect(component.errorMessage()).toBe(
      'Unable to load dashboard statistics. Please try again.'
    );

    expect(component.loading()).toBe(false);

  });

  // 8. Retry dashboard loading
  it('should reload dashboard summary when retrying', () => {

    const previousCalls = dashboardService.getSummary.mock.calls.length;

    component.loadDashboardSummary();

    expect(dashboardService.getSummary).toHaveBeenCalledTimes(
      previousCalls + 1
    );

    expect(component.summary()).toEqual(mockSummary);

  });

});
