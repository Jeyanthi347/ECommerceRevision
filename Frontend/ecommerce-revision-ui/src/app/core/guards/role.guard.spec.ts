
import { TestBed } from '@angular/core/testing';
import {
  Router,
  UrlTree,
  ActivatedRouteSnapshot,
  RouterStateSnapshot,
  provideRouter
} from '@angular/router';

import { roleGuard } from './role.guard';
import { AuthService } from '../../features/auth/services/auth.service';

describe('RoleGuard', () => {

  let router: Router;

  let authService: {
    isAuthenticated: ReturnType<typeof vi.fn>;
    hasRole: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {

    authService = {
      isAuthenticated: vi.fn(),
      hasRole: vi.fn(),
      logout: vi.fn()
    };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: authService
        }
      ]
    });

    router = TestBed.inject(Router);
  });

  function executeGuard(requiredRole: string) {
    const route = {
      data: {
        role: requiredRole
      }
    } as unknown as ActivatedRouteSnapshot;

    return TestBed.runInInjectionContext(() =>
      roleGuard(
        route,
        {} as RouterStateSnapshot
      )
    );
  }

  it('should redirect an unauthenticated user to login', () => {

    authService.isAuthenticated.mockReturnValue(false);

    const result = executeGuard('Admin');

    expect(result instanceof UrlTree).toBe(true);

    if (result instanceof UrlTree) {
      expect(router.serializeUrl(result)).toBe('/login');
    }
  });

  it('should allow an Admin to access Admin routes', () => {

    authService.isAuthenticated.mockReturnValue(true);
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    const result = executeGuard('Admin');

    expect(result).toBe(true);
  });

  it('should allow a Customer to access Customer routes', () => {

    authService.isAuthenticated.mockReturnValue(true);
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    const result = executeGuard('Customer');

    expect(result).toBe(true);
  });

  it('should redirect a Customer away from Admin routes', () => {

    authService.isAuthenticated.mockReturnValue(true);
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    const result = executeGuard('Admin');

    expect(result instanceof UrlTree).toBe(true);

    if (result instanceof UrlTree) {
      expect(router.serializeUrl(result)).toBe('/customer/home');
    }
  });

  it('should redirect an Admin away from Customer routes', () => {

    authService.isAuthenticated.mockReturnValue(true);
    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    const result = executeGuard('Customer');

    expect(result instanceof UrlTree).toBe(true);

    if (result instanceof UrlTree) {
      expect(router.serializeUrl(result)).toBe('/admin/dashboard');
    }
  });

  it('should logout a user without an assigned role', () => {

    authService.isAuthenticated.mockReturnValue(true);
    authService.hasRole.mockReturnValue(false);

    const result = executeGuard('Admin');

    expect(authService.logout).toHaveBeenCalled();
    expect(result instanceof UrlTree).toBe(true);

    if (result instanceof UrlTree) {
      expect(router.serializeUrl(result)).toBe('/login');
    }
  });

});
