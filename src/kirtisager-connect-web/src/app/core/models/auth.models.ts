export type OtpPurpose = 'Registration' | 'Login';

export interface UserProfile {
  id: string;
  mobileNumber: string;
  fullName: string;
  blockNumber: string;
  flatNumber: string;
  isActive: boolean;
  roles: string[];
}

export interface SessionInfo {
  expiresAt: string;
  lastUsedAt: string;
}

export interface AuthResponse {
  user: UserProfile;
  session?: SessionInfo;
  message: string;
}

export interface SendOtpRequest {
  mobileNumber: string;
  purpose: OtpPurpose;
}

export interface SendOtpResponse {
  otpChallengeId: string;
  expiresInSeconds: number;
  message: string;
}

export interface RegisterRequest {
  fullName: string;
  blockNumber: string;
  flatNumber: string;
  mobileNumber: string;
  otpChallengeId: string;
  otp: string;
}

export interface LoginRequest {
  mobileNumber: string;
  otpChallengeId: string;
  otp: string;
}

export interface PendingOtpContext {
  purpose: OtpPurpose;
  mobileNumber: string;
  otpChallengeId: string;
  expiresInSeconds: number;
  fullName?: string;
  blockNumber?: string;
  flatNumber?: string;
}

export interface ApiErrorResponse {
  error: string;
  message: string;
  details?: Record<string, string>;
}
