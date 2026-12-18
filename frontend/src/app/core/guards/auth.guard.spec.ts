
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { TokenService } from '../services/token.service';
import { authGuard } from './auth.guard';

describe('authGuard', () => {
  let tokenService: TokenService;
  let router: { navigate: ReturnType<typeof vi.fn> };

  const createValidToken = (): string => {
    const encode = (value: object): string =>
      btoa(JSON.stringify(value))
        .replace(/\+/g, '-')
        .replace(/\//g, '_')
        .replace(/=+$/, '');

    const header = encode({ alg: 'HS256', typ: 'JWT' });
    const payload = encode({
      exp: Math.floor(Date.now() / 1000) + 3600,
    });

    return `${header}.${payload}.test-signature`;
  };

  const executeGuard = () =>
    TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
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

  it('allows navigation when a valid, unexpired token exists', () => {
    tokenService.saveToken(createValidToken());

    expect(executeGuard()).toBe(true);
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('blocks navigation and redirects to login when no token exists', () => {
    expect(executeGuard()).toBe(false);
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });
});
