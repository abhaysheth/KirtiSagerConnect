import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { BehaviorSubject, Observable, firstValueFrom, map, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthResponse,
  LoginRequest,
  OtpPurpose,
  PendingOtpContext,
  RegisterRequest,
  SendOtpResponse,
  UserProfile,
} from '../models/auth.models';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  readonly sessionUnavailable = signal(false);
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiBaseUrl}/auth`;

  private readonly currentUserSubject = new BehaviorSubject<UserProfile | null>(null);
  readonly currentUser$ = this.currentUserSubject.asObservable();
  readonly isAuthenticated$ = this.currentUser$.pipe(map((user) => user !== null));

  private pendingOtpContext: PendingOtpContext | null = null;

  get currentUser(): UserProfile | null {
    return this.currentUserSubject.value;
  }

  get isAuthenticated(): boolean {
    return this.currentUserSubject.value !== null;
  }

  setPendingOtpContext(context: PendingOtpContext): void {
    this.pendingOtpContext = context;
  }

  getPendingOtpContext(): PendingOtpContext | null {
    return this.pendingOtpContext;
  }

  clearPendingOtpContext(): void {
    this.pendingOtpContext = null;
  }

  async initializeSession(): Promise<void> {
    this.sessionUnavailable.set(false);
    try {
      const response = await firstValueFrom(
        this.http.get<AuthResponse>(`${this.apiUrl}/me`)
      );
      this.currentUserSubject.next(response?.user ?? null);
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        this.currentUserSubject.next(null);
      } else {
        this.sessionUnavailable.set(true);
      }
    }
  }

  sendOtp(mobileNumber: string, purpose: OtpPurpose): Observable<SendOtpResponse> {
    return this.http.post<SendOtpResponse>(`${this.apiUrl}/send-otp`, {
      mobileNumber,
      purpose,
    });
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/register`, request).pipe(
      tap((res) => {
        this.currentUserSubject.next(res.user);
        this.clearPendingOtpContext();
      })
    );
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/login`, request).pipe(
      tap((res) => {
        this.currentUserSubject.next(res.user);
        this.clearPendingOtpContext();
      })
    );
  }

  getMe(): Observable<AuthResponse> {
    return this.http.get<AuthResponse>(`${this.apiUrl}/me`).pipe(
      tap((res) => this.currentUserSubject.next(res.user))
    );
  }

  logout(): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/logout`, {}).pipe(
      tap(() => {
        this.currentUserSubject.next(null);
        this.clearPendingOtpContext();
      })
    );
  }
}
