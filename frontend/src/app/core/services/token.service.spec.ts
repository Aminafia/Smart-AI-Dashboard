import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { TokenService } from './token.service';

describe('TokenService', () => {
  let service: TokenService;

  const createToken = (payload: object): string => {
    const encode = (value: object): string =>
      btoa(JSON.stringify(value))
        .replace(/\+/g, '-')
        .replace(/\//g, '_')
        .replace(/=+$/, '');

    return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(payload)}.test-signature`;
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    service = TestBed.inject(TokenService);
  });

  afterEach(() => localStorage.clear());

  it('stores a token under the application token key', () => {
    service.saveToken('jwt-token');

    expect(localStorage.getItem('token')).toBe('jwt-token');
  });

  it('returns the stored token', () => {
    localStorage.setItem('token', 'jwt-token');

    expect(service.getToken()).toBe('jwt-token');
  });

  it('returns null when no token exists', () => {
    expect(service.getToken()).toBeNull();
  });

  it('removes the stored token', () => {
    service.saveToken('jwt-token');

    service.removeToken();

    expect(service.getToken()).toBeNull();
  });

  it('reports logged-in state for a token with a future expiry', () => {
    const token = createToken({
      exp: Math.floor(Date.now() / 1000) + 600,
    });

    service.saveToken(token);

    expect(service.isLoggedIn()).toBe(true);
    expect(service.getToken()).toBe(token);
  });

  it('rejects and removes an expired token', () => {
    const token = createToken({
      exp: Math.floor(Date.now() / 1000) - 600,
    });

    service.saveToken(token);

    expect(service.isLoggedIn()).toBe(false);
    expect(service.getToken()).toBeNull();
  });

  it('rejects and removes a malformed token', () => {
    service.saveToken('this-is-not-a-valid-jwt');

    expect(service.isLoggedIn()).toBe(false);
    expect(service.getToken()).toBeNull();
  });

  it('rejects and removes a token without an expiry claim', () => {
    service.saveToken(createToken({ sub: 'test-user' }));

    expect(service.isLoggedIn()).toBe(false);
    expect(service.getToken()).toBeNull();
  });

  it('rejects and removes a token with a non-numeric expiry', () => {
    service.saveToken(createToken({ exp: 'not-a-timestamp' }));

    expect(service.isLoggedIn()).toBe(false);
    expect(service.getToken()).toBeNull();
  });

  it('rejects and removes a token with an infinite expiry', () => {
    service.saveToken(createToken({ exp: Infinity }));

    expect(service.isLoggedIn()).toBe(false);
    expect(service.getToken()).toBeNull();
  });
});
