import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { ApiErrorResponse } from '../../../core/models/auth.models';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <div class="auth-container">
      <div class="auth-card">
        <div class="brand-header">
          <div class="brand-logo" aria-hidden="true">KC</div>
          <h1>Kirtisagar Connect</h1>
          <p class="subtitle">Welcome back! Sign in with your mobile</p>
        </div>

        <form [formGroup]="form" (ngSubmit)="onSubmit()" novalidate>
          <div class="form-group">
            <label for="loginMobile">Mobile Number</label>
            <div class="phone-input-wrapper">
              <span class="country-prefix">+91</span>
              <input
                id="loginMobile"
                type="tel"
                inputmode="numeric"
                maxlength="10"
                formControlName="mobileNumber"
                placeholder="10-digit registered mobile"
                autocomplete="tel-national"
                [attr.aria-describedby]="form.get('mobileNumber')?.invalid && form.get('mobileNumber')?.touched ? 'login-mobile-err' : null"
              />
            </div>
            @if (form.get('mobileNumber')?.invalid && form.get('mobileNumber')?.touched) {
              <span id="login-mobile-err" class="field-error">Enter a valid 10-digit mobile number.</span>
            }
          </div>

          @if (errorMessage()) {
            <div class="alert alert-error" role="alert">
              <span>{{ errorMessage() }}</span>
              @if (showRegisterLink()) {
                <a routerLink="/register" class="inline-link">Register now →</a>
              }
            </div>
          }

          <button type="submit" class="btn btn-primary" [disabled]="form.invalid || loading()">
            {{ loading() ? 'Sending OTP...' : 'Send OTP' }}
          </button>
        </form>

        <div class="auth-footer">
          <span>Don't have an account?</span>
          <a routerLink="/register">Register →</a>
        </div>
      </div>
    </div>
  `,
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly showRegisterLink = signal(false);

  readonly form = this.fb.nonNullable.group({
    mobileNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
  });

  onSubmit(): void {
    if (this.form.invalid || this.loading()) return;

    this.loading.set(true);
    this.errorMessage.set(null);
    this.showRegisterLink.set(false);

    const { mobileNumber } = this.form.getRawValue();
    const e164Mobile = `+91${mobileNumber.trim()}`;

    this.authService.sendOtp(e164Mobile, 'Login').subscribe({
      next: (res) => {
        this.loading.set(false);
        this.authService.setPendingOtpContext({
          purpose: 'Login',
          mobileNumber: e164Mobile,
          otpChallengeId: res.otpChallengeId,
          expiresInSeconds: res.expiresInSeconds,
        });
        this.router.navigate(['/verify-otp']);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        const apiError = err.error as ApiErrorResponse | undefined;
        this.errorMessage.set(apiError?.message ?? 'Failed to send OTP. Please try again.');
        if (err.status === 404 || apiError?.error === 'USER_NOT_FOUND') {
          this.showRegisterLink.set(true);
        }
      },
    });
  }
}
