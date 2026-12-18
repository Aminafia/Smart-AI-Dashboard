/*
Purpose: authInterceptor automatically attaches a JWT token to the Authorization header of outgoing HTTP requests if the user is logged in. 
It checks for the presence and validity of the token using the `TokenService`. If the token is missing or invalid, it allows the request to proceed without an Authorization header.
*/

import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TokenService } from '../services/token.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const tokenService = inject(TokenService);

  // If no token or malformed/expired token, remove it from localStorage.
  // If no token then handoff the HttpRequest `req` to the next interceptor in the chain without an Authorization Header
  if (!tokenService.isLoggedIn()) {
    return next(req);
  }

  const token = tokenService.getToken();

  if (!token) {
    return next(req);
  }

  // Clone the Request & Attach the Header 
  const authRequest = req.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`,
    },
  });

  // Send the modified cloned request (now carry Authrization Header) to the next interceptor in the chain or to the backend if no more interceptors exist.
  return next(authRequest);
};
