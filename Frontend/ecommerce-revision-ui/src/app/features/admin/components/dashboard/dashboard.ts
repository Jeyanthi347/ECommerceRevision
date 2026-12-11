
import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../../auth/services/auth.service';
import { DashboardService } from '../../services/dashboard.service';
import { DashboardSummary } from '../../models/dashboard.model';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css'
})
export class Dashboard implements OnInit {

  private readonly authService = inject(AuthService);
  private readonly dashboardService = inject(DashboardService);

  // Store Dashboard summary using Angular Signals.
  summary = signal<DashboardSummary | null>(null);

  // Track API loading state.
  loading = signal<boolean>(true);

  // Store API error messages.
  errorMessage = signal<string>('');

  // Format total sales as Indian currency.
  formattedSales = computed(() => {
    const total = this.summary()?.totalSales ?? 0;

    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: 'INR',
      maximumFractionDigits: 2
    }).format(total);
  });

  get adminName(): string {
    return this.authService.getUser()?.fullName ?? 'Admin';
  }

  ngOnInit(): void {
    this.loadDashboardSummary();
  }

  // Fetch summary data from the backend.
  loadDashboardSummary(): void {

    this.loading.set(true);
    this.errorMessage.set('');

    this.dashboardService.getSummary().subscribe({

      next: (response) => {
        this.summary.set(response);
        this.loading.set(false);
      },

      error: (error) => {
        console.error('Dashboard summary error:', error);

        this.errorMessage.set(
          'Unable to load dashboard statistics. Please try again.'
        );

        this.loading.set(false);
      }

    });
  }
}
