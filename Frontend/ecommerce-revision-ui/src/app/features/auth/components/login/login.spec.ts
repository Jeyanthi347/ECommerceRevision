
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { Login } from './login';
import { AuthService } from '../../services/auth.service';
import { AuthResponse } from '../../models/auth-response.model';

describe('Login', () => {

  let component: Login;
  let fixture: ComponentFixture<Login>;
  let authService: {
    login: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  const mockResponse: AuthResponse = {
    userId: 'user-123',
    fullName: 'Test User',
    email: 'test@trendora.com',
    accessToken: 'test-token',
    expiresAt: '2026-12-08T22:00:00Z',
    roles: ['Customer']
  };

  beforeEach(async () => {

    authService = {
      login: vi.fn(),
      logout: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: authService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;

    router = TestBed.inject(Router);

    fixture.detectChanges();
  });

  it('should create the login component', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize an invalid form', () => {
    expect(component.loginForm.invalid).toBe(true);
  });

  it('should require email', () => {
    component.loginForm.controls.email.setValue('');

    expect(component.loginForm.controls.email.hasError('required')).toBe(true);
  });

  it('should validate email format', () => {
    component.loginForm.controls.email.setValue('invalid-email');

    expect(component.loginForm.controls.email.hasError('email')).toBe(true);
  });

  it('should require password', () => {
    component.loginForm.controls.password.setValue('');

    expect(component.loginForm.controls.password.hasError('required')).toBe(true);
  });

  it('should not call login when the form is invalid', () => {
    component.onSubmit();

    expect(authService.login).not.toHaveBeenCalled();
    expect(component.loginForm.touched).toBe(true);
  });

  it('should login successfully as Customer', () => {
    authService.login.mockReturnValue(of(mockResponse));

    const navigateSpy = vi.spyOn(router, 'navigate');

    component.loginForm.setValue({
      email: 'test@trendora.com',
      password: 'Trendora@123'
    });

    component.onSubmit();

    expect(authService.login).toHaveBeenCalledWith({
      email: 'test@trendora.com',
      password: 'Trendora@123'
    });

    expect(navigateSpy).toHaveBeenCalledWith(['/customer/home']);
    expect(component.isSubmitting).toBe(false);
  });

  it('should navigate Admin to dashboard', () => {
    authService.login.mockReturnValue(of({
      ...mockResponse,
      roles: ['Admin']
    }));

    const navigateSpy = vi.spyOn(router, 'navigate');

    component.loginForm.setValue({
      email: 'admin@trendora.com',
      password: 'Trendora@123'
    });

    component.onSubmit();

    expect(navigateSpy).toHaveBeenCalledWith(['/admin/dashboard']);
  });

  it('should display an error for invalid credentials', () => {
    authService.login.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'Invalid email or password.'
        }
      }))
    );

    component.loginForm.setValue({
      email: 'test@trendora.com',
      password: 'WrongPassword@123'
    });

    component.onSubmit();

    expect(component.errorMessage).toBe('Invalid email or password.');
    expect(component.isSubmitting).toBe(false);
  });

  it('should logout when the account has no assigned role', () => {
    authService.login.mockReturnValue(of({
      ...mockResponse,
      roles: []
    }));

    component.loginForm.setValue({
      email: 'test@trendora.com',
      password: 'Trendora@123'
    });

    component.onSubmit();

    expect(authService.logout).toHaveBeenCalled();
    expect(component.errorMessage).toBe(
      'Your account does not have an assigned role.'
    );
  });

});
