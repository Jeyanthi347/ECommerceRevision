import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { Navbar } from './navbar';
import { AuthService } from '../../../features/auth/services/auth.service';

describe('Navbar', () => {

  let component: Navbar;
  let fixture: ComponentFixture<Navbar>;
  let router: Router;

  let authService: {
    isAuthenticated: ReturnType<typeof vi.fn>;
    hasRole: ReturnType<typeof vi.fn>;
    getUser: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {

    authService = {
      isAuthenticated: vi.fn().mockReturnValue(false),
      hasRole: vi.fn().mockReturnValue(false),
      getUser: vi.fn().mockReturnValue(null),
      logout: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [Navbar],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: authService
        }
      ]
    }).compileComponents();

    router = TestBed.inject(Router);
  });

  // Create component after configuring authentication state
  function createComponent(): void {
    fixture = TestBed.createComponent(Navbar);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  // 1. Component creation
  it('should create the navbar component', () => {

    createComponent();

    expect(component).toBeTruthy();
  });

  // 2. Guest navigation
  it('should display Login and Register links for guests', () => {

    createComponent();

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Login');
    expect(compiled.textContent).toContain('Register');
    expect(compiled.textContent).not.toContain('Logout');
  });

  // 3. Admin navigation
  it('should display admin navigation links for Admin users', () => {

    authService.isAuthenticated.mockReturnValue(true);

    authService.hasRole.mockImplementation(
      (role: string) => role === 'Admin'
    );

    authService.getUser.mockReturnValue({
      userId: 'admin-1',
      fullName: 'Admin User',
      email: 'admin@test.com'
    });

    createComponent();

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Dashboard');
    expect(compiled.textContent).toContain('Categories');
    expect(compiled.textContent).toContain('Products');
    expect(compiled.textContent).toContain('Inventory');
    expect(compiled.textContent).toContain('Admin User');
    expect(compiled.textContent).toContain('Logout');
  });

  // 4. Customer navigation
  it('should display customer navigation links for Customer users', () => {

    authService.isAuthenticated.mockReturnValue(true);

    authService.hasRole.mockImplementation(
      (role: string) => role === 'Customer'
    );

    authService.getUser.mockReturnValue({
      userId: 'customer-1',
      fullName: 'Customer User',
      email: 'customer@test.com'
    });

    createComponent();

    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.textContent).toContain('Home');
    expect(compiled.textContent).toContain('Products');
    expect(compiled.textContent).toContain('Cart');
    expect(compiled.textContent).toContain('My Orders');
    expect(compiled.textContent).toContain('Customer User');
    expect(compiled.textContent).toContain('Logout');

    expect(compiled.textContent).not.toContain('Inventory');
  });

  // 5. Logout
  it('should logout the user and navigate to login', () => {

    createComponent();

    const navigateSpy = vi.spyOn(router, 'navigate')
      .mockResolvedValue(true);

    component.logout();

    expect(authService.logout).toHaveBeenCalled();
    expect(navigateSpy).toHaveBeenCalledWith(['/login']);
  });

  // 6. User name
  it('should return an empty name when user details are unavailable', () => {

    authService.getUser.mockReturnValue(null);

    createComponent();

    expect(component.userName).toBe('');
  });

});