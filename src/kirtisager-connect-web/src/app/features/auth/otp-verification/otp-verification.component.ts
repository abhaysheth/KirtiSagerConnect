import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { ApiErrorResponse, PendingOtpContext } from '../../../core/models/auth.models';

@Component({
  selector: 'app-otp-verification',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="auth-container">
      <div class="auth-card">
        <button type="button" class="back-btn" (click)="goBack()">← Back</button>

        <div class="brand-header">
          <h1>Verify Your Number</h1>
          <p class="subtitle">
            Enter the 6-digit OTP sent to <strong>{{ maskedMobile() }}</strong>
          </p>
        </div>

        <form (ngSubmit)="verifyOtp()" novalidate>
          <div class="form-group">
            <label for="otpInput" class="sr-only">6-digit OTP</label>
            <input
              id="otpInput"
              name="otp"
              type="text"
              inputmode="numeric"
              autocomplete="one-time-code"
              maxlength="6"
              class="otp-single-input"
              placeholder="● ● ● ● ● ●"
              [(ngModel)]="otpCode"
              (ngModelChange)="onOtpChange($event)"
              autofocus
            />
          </div>

          @if (errorMessage()) {
            <div class="alert alert-error" role="alert">
              {{ errorMessage() }}
            </div>
          }

          @if (infoMessage()) {
            <div class="alert alert-info" role="status">
              {{ infoMessage() }}
            </div>
          }

          <button
            type="submit"
            class="btn btn-primary"
            [disabled]="otpCode.length !== 6 || loading()"
          >
            {{ loading() ? 'Verifying...' : 'Verify OTP' }}
          </button>
        </form>

        <div class="resend-section">
          <span>Didn't receive the OTP?</span>
          @if (cooldownSeconds() > 0) {
            <span class="cooldown-text">Resend OTP in {{ cooldownSeconds() }}s</span>
          } @else {
            <button
              type="button"
              class="link-btn"
              (click)="resendOtp()"
              [disabled]="resending()"
            >
              {{ resending() ? 'Sending...' : 'Resend OTP' }}
            </button>
          }
        </div>
      </div>
    </div>
  `,
})
export class OtpVerificationComponent implements OnInit, OnDestroy {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  context: PendingOtpContext | null = null;
  otpCode = '';

  readonly loading = signal(false);
  readonly resending = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly infoMessage = signal<string | null>(null);
  readonly cooldownSeconds = signal(30);
  readonly maskedMobile = signal('');

  private resendCount = 0;
  private timerId: ReturnType<typeof setInterval> | null = null;

  ngOnInit(): void {
    this.context = this.authService.getPendingOtpContext();
    if (!this.context) {
      this.router.navigate(['/login']);
      return;
    }

    this.maskedMobile.set(this.maskMobile(this.context.mobileNumber));
    this.startCooldown(30);
  }

  ngOnDestroy(): void {
    this.clearTimer();
  }

  onOtpChange(value: string): void {
    this.otpCode = value.replace(/\D/g, '').slice(0, 6);
    this.errorMessage.set(null);
    if (this.otpCode.length === 6) {
      this.verifyOtp();
    }
  }

  verifyOtp(): void {
    if (!this.context || this.otpCode.length !== 6 || this.loading()) return;

    this.loading.set(true);
    this.errorMessage.set(null);
    this.infoMessage.set(null);

    if (this.context.purpose === 'Registration') {
      this.authService
        .register({
          fullName: this.context.fullName ?? '',
          blockNumber: this.context.blockNumber ?? '',
          flatNumber: this.context.flatNumber ?? '',
          mobileNumber: this.context.mobileNumber,
          otpChallengeId: this.context.otpChallengeId,
          otp: this.otpCode,
        })
        .subscribe({
          next: () => {
            this.loading.set(false);
            this.router.navigate(['/dashboard']);
          },
          error: (err: HttpErrorResponse) => this.handleVerifyError(err),
        });
    } else {
      this.authService
        .login({
          mobileNumber: this.context.mobileNumber,
          otpChallengeId: this.context.otpChallengeId,
          otp: this.otpCode,
        })
        .subscribe({
          next: () => {
            this.loading.set(false);
            this.router.navigate(['/dashboard']);
          },
          error: (err: HttpErrorResponse) => this.handleVerifyError(err),
        });
    }
  }

  resendOtp(): void {
    if (!this.context || this.cooldownSeconds() > 0 || this.resending()) return;

    this.resending.set(true);
    this.errorMessage.set(null);
    this.infoMessage.set(null);

    this.authService.sendOtp(this.context.mobileNumber, this.context.purpose).subscribe({
      next: (res) => {
        this.resending.set(false);
        this.context = {
          ...this.context!,
          otpChallengeId: res.otpChallengeId,
          expiresInSeconds: res.expiresInSeconds,
        };
        this.authService.setPendingOtpContext(this.context);
        this.otpCode = '';
        this.infoMessage.set('A new OTP has been sent to your mobile.');
        this.resendCount += 1;
        this.startCooldown(this.resendCount >= 1 ? 60 : 30);
      },
      error: (err: HttpErrorResponse) => {
        this.resending.set(false);
        const apiError = err.error as ApiErrorResponse | undefined;
        this.errorMessage.set(apiError?.message ?? 'Failed to resend OTP.');
      },
    });
  }

  goBack(): void {
    const target = this.context?.purpose === 'Registration' ? '/register' : '/login';
    this.authService.clearPendingOtpContext();
    this.router.navigate([target]);
  }

  private handleVerifyError(err: HttpErrorResponse): void {
    this.loading.set(false);
    const apiError = err.error as ApiErrorResponse | undefined;
    this.errorMessage.set(apiError?.message ?? 'OTP verification failed. Please try again.');
    this.otpCode = '';
  }

  private startCooldown(seconds: number): void {
    this.clearTimer();
    this.cooldownSeconds.set(seconds);
    this.timerId = setInterval(() => {
      const current = this.cooldownSeconds();
      if (current <= 1) {
        this.cooldownSeconds.set(0);
        this.clearTimer();
      } else {
        this.cooldownSeconds.set(current - 1);
      }
    }, 1000);
  }

  private clearTimer(): void {
    if (this.timerId) {
      clearInterval(this.timerId);
      this.timerId = null;
    }
  }

  private maskMobile(mobile: string): string {
    if (mobile.length <= 4) return mobile;
    return `${mobile.slice(0, 3)}****${mobile.slice(-4)}`;
  }
}
