
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../auth/services/auth.service';

@Component({
  selector: 'app-customer-home',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.css'
})
export class CustomerHome {

  private authService = inject(AuthService);

  get customerName(): string {
    return this.authService.getUser()?.fullName ?? 'Customer';
  }
}
