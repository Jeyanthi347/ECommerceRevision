
import { Component, inject } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router , RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule,RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login {

  private formBuilder = inject(FormBuilder);
  private authService = inject(AuthService);
  private router = inject(Router);

  isSubmitting = false;
  errorMessage = '';

  loginForm = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required]
  });

  onSubmit(): void {

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = '';

    this.authService.login(this.loginForm.getRawValue()).subscribe({
      next: (response) => {

        this.isSubmitting = false;

        if (response.roles.includes('Admin')) {
          this.router.navigate(['/admin/dashboard']);
        }
        else if (response.roles.includes('Customer')) {
          this.router.navigate(['/customer/home']);
        }
        else {
          this.authService.logout();
          this.errorMessage = 'Your account does not have an assigned role.';
        }
      },

      error: (error) => {

        this.isSubmitting = false;

        this.errorMessage =
          error.error?.message || 'Invalid email or password.';
      }
    });
  }
}
