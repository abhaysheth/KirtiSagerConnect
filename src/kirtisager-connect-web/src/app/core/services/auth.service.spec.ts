import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { AuthService } from './auth.service';
describe('Session restoration',()=>{
 function setup(){TestBed.configureTestingModule({providers:[provideHttpClient(),provideHttpClientTesting()]});return {auth:TestBed.inject(AuthService),http:TestBed.inject(HttpTestingController)};}
 it('distinguishes a network error from an expired session and can retry',async()=>{
  const {auth,http}=setup();const first=auth.initializeSession();http.expectOne('/api/v1/auth/me').error(new ProgressEvent('offline'));await first;
  expect(auth.sessionUnavailable()).toBe(true);
  const retry=auth.initializeSession();http.expectOne('/api/v1/auth/me').flush({user:{fullName:'Test Resident'}});await retry;
  expect(auth.sessionUnavailable()).toBe(false);expect(auth.isAuthenticated).toBe(true);http.verify();
 });
 it('clears an invalid session without treating it as offline',async()=>{
  const {auth,http}=setup();const work=auth.initializeSession();http.expectOne('/api/v1/auth/me').flush({}, {status:401,statusText:'Unauthorized'});await work;
  expect(auth.currentUser).toBe(null);expect(auth.sessionUnavailable()).toBe(false);http.verify();
 });
});
