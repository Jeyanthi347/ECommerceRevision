
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { Register } from './register';
import { AuthService } from '../../services/auth.service';
import { AuthResponse } from '../../models/auth-response.model';

describe('Register', () => {

  let component: Register;
  let fixture: ComponentFixture<Register>;

  let authService: {
    register: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };

  let router: Router;

  const mockResponse: AuthResponse = {
    userId: 'customer-123',
    fullName: 'Test Customer',
    email: 'customer@trendora.com',
    accessToken: 'test-jwt-token',
    expiresAt: '2026-12-08T23:00:00Z',
    roles: ['Customer']
  };

  beforeEach(async () => {

    authService = {
      register: vi.fn(),
      logout: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [Register],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: authService
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Register);
    component = fixture.componentInstance;

    router = TestBed.inject(Router);

    fixture.detectChanges();
  });

  it('should create the registration component', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize an invalid form', () => {
    expect(component.registerForm.invalid).toBe(true);
  });

  it('should require full name', () => {
    component.registerForm.controls.fullName.setValue('');

    expect(
      component.registerForm.controls.fullName.hasError('required')
    ).toBe(true);
  });

  it('should validate minimum full name length', () => {
    component.registerForm.controls.fullName.setValue('A');

    expect(
      component.registerForm.controls.fullName.hasError('minlength')
    ).toBe(true);
  });

  it('should validate email format', () => {
    component.registerForm.controls.email.setValue('invalid-email');

    expect(
      component.registerForm.controls.email.hasError('email')
    ).toBe(true);
  });

  it('should require password', () => {
    component.registerForm.controls.password.setValue('');

    expect(
      component.registerForm.controls.password.hasError('required')
    ).toBe(true);
  });

  it('should validate minimum password length', () => {
    component.registerForm.controls.password.setValue('short');

    expect(
      component.registerForm.controls.password.hasError('minlength')
    ).toBe(true);
  });

  it('should not call registration when the form is invalid', () => {
    component.onSubmit();

    expect(authService.register).not.toHaveBeenCalled();
    expect(component.registerForm.touched).toBe(true);
  });

  it('should register a Customer successfully', () => {

    authService.register.mockReturnValue(of(mockResponse));

    const navigateSpy = vi.spyOn(router, 'navigate');

    component.registerForm.setValue({
      fullName: 'Test Customer',
      email: 'customer@trendora.com',
      password: 'Trendora@123'
    });

    component.onSubmit();

    expect(authService.register).toHaveBeenCalledWith({
      fullName: 'Test Customer',
      email: 'customer@trendora.com',
      password: 'Trendora@123'
    });

    expect(navigateSpy).toHaveBeenCalledWith(['/customer/home']);
    expect(component.isSubmitting).toBe(false);
  });

  it('should display an error when registration fails', () => {

    authService.register.mockReturnValue(
      throwError(() => ({
        error: {
          message: 'An account with this email already exists.'
        }
      }))
    );

    component.registerForm.setValue({
      fullName: 'Test Customer',
      email: 'customer@trendora.com',
      password: 'Trendora@123'
    });

    component.onSubmit();

    expect(component.errorMessage).toBe(
      'An account with this email already exists.'
    );

    expect(component.isSubmitting).toBe(false);
  });

  it('should logout if the Customer role is not assigned', () => {

    authService.register.mockReturnValue(of({
      ...mockResponse,
      roles: []
    }));

    component.registerForm.setValue({
      fullName: 'Test Customer',
      email: 'customer@trendora.com',
      password: 'Trendora@123'
    });

    component.onSubmit();

    expect(authService.logout).toHaveBeenCalled();

    expect(component.errorMessage).toBe(
      'Customer role was not assigned to your account.'
    );
  });

});
