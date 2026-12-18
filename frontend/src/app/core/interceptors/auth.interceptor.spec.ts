import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { TokenService } from '../services/token.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let httpMock: HttpTestingController;
  let tokenService: TokenService;

  const createToken = (expiry: number): string => {
    const encode = (value: object): string =>
      btoa(JSON.stringify(value))
        .replace(/\+/g, '-')
        .replace(/\//g, '_')
        .replace(/=+$/, '');

    const header = encode({ alg: 'HS256', typ: 'JWT' });
    const payload = encode({ exp: expiry });

    return `${header}.${payload}.test-signature`;
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    httpMock = TestBed.inject(HttpTestingController);
    tokenService = TestBed.inject(TokenService);
    localStorage.clear();
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('adds a Bearer token when a valid, unexpired token is stored', () => {
    const futureExpiry = Math.floor(Date.now() / 1000) + 3600;
    tokenService.saveToken(createToken(futureExpiry));

    TestBed.inject(HttpClient).get('/api/private').subscribe();

    const req = httpMock.expectOne('/api/private');

    expect(req.request.headers.get('Authorization')).toBe(
      `Bearer ${tokenService.getToken()}`,
    );

    req.flush({});
  });

  it('does not add an Authorization header when no token exists', () => {
    TestBed.inject(HttpClient).get('/api/public').subscribe();

    const req = httpMock.expectOne('/api/public');

    expect(req.request.headers.has('Authorization')).toBe(false);

    req.flush({});
  });

  it('does not attach an expired token and removes it', () => {
    const pastExpiry = Math.floor(Date.now() / 1000) - 3600;
    tokenService.saveToken(createToken(pastExpiry));

    TestBed.inject(HttpClient).get('/api/private').subscribe();

    const req = httpMock.expectOne('/api/private');

    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(tokenService.getToken()).toBeNull();

    req.flush({});
  });

  it('does not attach a malformed token and removes it', () => {
    tokenService.saveToken('malformed-token');

    TestBed.inject(HttpClient).get('/api/private').subscribe();

    const req = httpMock.expectOne('/api/private');

    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(tokenService.getToken()).toBeNull();

    req.flush({});
  });
});
