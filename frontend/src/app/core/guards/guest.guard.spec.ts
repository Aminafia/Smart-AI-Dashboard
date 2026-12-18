
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { TokenService } from '../services/token.service';
import { guestGuard } from './guest.guard';

describe('guestGuard', () => {
  let tokenService: TokenService;
  let router: { navigate: ReturnType<typeof vi.fn> };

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

  const executeGuard = () =>
    TestBed.runInInjectionContext(() =>
      guestGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    );

  beforeEach(() => {
    localStorage.clear();
    router = { navigate: vi.fn().mockResolvedValue(true) };

    TestBed.configureTestingModule({
      providers: [TokenService, { provide: Router, useValue: router }],
    });

    tokenService = TestBed.inject(TokenService);
  });

  afterEach(() => localStorage.clear());

  it('allows navigation for a visitor without a token', () => {
    expect(executeGuard()).toBe(true);
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('redirects authenticated users to the dashboard', () => {
    const futureExpiry = Math.floor(Date.now() / 1000) + 3600;
    tokenService.saveToken(createToken(futureExpiry));

    expect(executeGuard()).toBe(false);
    expect(router.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('allows navigation and removes an expired token', () => {
    const pastExpiry = Math.floor(Date.now() / 1000) - 3600;
    tokenService.saveToken(createToken(pastExpiry));

    expect(executeGuard()).toBe(true);
    expect(tokenService.getToken()).toBeNull();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('allows navigation and removes a malformed token', () => {
    tokenService.saveToken('malformed-token');

    expect(executeGuard()).toBe(true);
    expect(tokenService.getToken()).toBeNull();
    expect(router.navigate).not.toHaveBeenCalled();
  });
});
