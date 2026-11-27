import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { ApiErrorResponse } from '../../../core/models/auth.models';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <div class="auth-container">
      <div class="auth-card">
        <div class="brand-header">
          <div class="brand-logo" aria-hidden="true">KC</div>
          <h1>Kirtisagar Connect</h1>
          <p class="subtitle">Create your resident account</p>
        </div>

        <form [formGroup]="form" (ngSubmit)="onSubmit()" novalidate>
          <div class="form-group">
            <label for="fullName">Full Name</label>
            <input
              id="fullName"
              type="text"
              formControlName="fullName"
              placeholder="Enter your full name"
              autocomplete="name"
              [attr.aria-describedby]="form.get('fullName')?.invalid && form.get('fullName')?.touched ? 'fullName-err' : null"
            />
            @if (form.get('fullName')?.invalid && form.get('fullName')?.touched) {
              <span id="fullName-err" class="field-error">Full name is required (min 2 characters).</span>
            }
          </div>

          <div class="form-row">
            <div class="form-group">
              <label for="blockNumber">Block Number</label>
              <input
                id="blockNumber"
                type="text"
                formControlName="blockNumber"
                placeholder="e.g., A, B1"
                [attr.aria-describedby]="form.get('blockNumber')?.invalid && form.get('blockNumber')?.touched ? 'block-err' : null"
              />
              @if (form.get('blockNumber')?.invalid && form.get('blockNumber')?.touched) {
                <span id="block-err" class="field-error">Block number is required.</span>
              }
            </div>

            <div class="form-group">
              <label for="flatNumber">Flat Number</label>
              <input
                id="flatNumber"
                type="text"
                formControlName="flatNumber"
                placeholder="e.g., 101"
                [attr.aria-describedby]="form.get('flatNumber')?.invalid && form.get('flatNumber')?.touched ? 'flat-err' : null"
              />
              @if (form.get('flatNumber')?.invalid && form.get('flatNumber')?.touched) {
                <span id="flat-err" class="field-error">Flat number is required.</span>
              }
            </div>
          </div>

          <div class="form-group">
            <label for="mobileNumber">Mobile Number</label>
            <div class="phone-input-wrapper">
              <span class="country-prefix">+91</span>
              <input
                id="mobileNumber"
                type="tel"
                inputmode="numeric"
                maxlength="10"
                formControlName="mobileNumber"
                placeholder="10-digit mobile number"
                autocomplete="tel-national"
                [attr.aria-describedby]="form.get('mobileNumber')?.invalid && form.get('mobileNumber')?.touched ? 'mobile-err' : null"
              />
            </div>
            @if (form.get('mobileNumber')?.invalid && form.get('mobileNumber')?.touched) {
              <span id="mobile-err" class="field-error">Enter a valid 10-digit mobile number.</span>
            }
          </div>

          @if (errorMessage()) {
            <div class="alert alert-error" role="alert">
              <span>{{ errorMessage() }}</span>
              @if (showLoginLink()) {
                <a routerLink="/login" class="inline-link">Go to Login →</a>
              }
            </div>
          }

          <button type="submit" class="btn btn-primary" [disabled]="form.invalid || loading()">
            {{ loading() ? 'Sending OTP...' : 'Send OTP' }}
          </button>
        </form>

        <div class="auth-footer">
          <span>Already have an account?</span>
          <a routerLink="/login">Login →</a>
        </div>
      </div>
    </div>
  `,
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly showLoginLink = signal(false);

  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(200)]],
    blockNumber: ['', [Validators.required, Validators.maxLength(20)]],
    flatNumber: ['', [Validators.required, Validators.maxLength(20)]],
    mobileNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
  });

  onSubmit(): void {
    if (this.form.invalid || this.loading()) return;

    this.loading.set(true);
    this.errorMessage.set(null);
    this.showLoginLink.set(false);

    const { fullName, blockNumber, flatNumber, mobileNumber } = this.form.getRawValue();
    const e164Mobile = `+91${mobileNumber.trim()}`;

    this.authService.sendOtp(e164Mobile, 'Registration').subscribe({
      next: (res) => {
        this.loading.set(false);
        this.authService.setPendingOtpContext({
          purpose: 'Registration',
          mobileNumber: e164Mobile,
          otpChallengeId: res.otpChallengeId,
          expiresInSeconds: res.expiresInSeconds,
          fullName: fullName.trim(),
          blockNumber: blockNumber.trim(),
          flatNumber: flatNumber.trim(),
        });
        this.router.navigate(['/verify-otp']);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        const apiError = err.error as ApiErrorResponse | undefined;
        this.errorMessage.set(apiError?.message ?? 'Failed to send OTP. Please try again.');
        if (err.status === 409 || apiError?.error === 'USER_ALREADY_EXISTS') {
          this.showLoginLink.set(true);
        }
      },
    });
  }
}
