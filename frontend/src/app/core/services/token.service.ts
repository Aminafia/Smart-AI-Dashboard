/*
JWT token has 3 parts:
1. Header (JSON): Says what kind of token this is (JWT) and which signing algorithm was used (e.g., HS256).
2. Payload (JSON): Holds the actual data ("claims"), like the user's ID, role, and expiration timestamp (exp).
3. Signature: The server takes the encoded header and payload, combines them with a secret key (which only the server knows), and hashes them. This creates a unique fingerprint that prevents users from tampering with the payload.
*/

import { Injectable } from '@angular/core';

interface JwtPayload { 
  exp?: number;
}

@Injectable({
  providedIn: 'root',
})
export class TokenService {
  private readonly tokenKey = 'token'; // localStorage key, can  rename just here if required

  saveToken(token: string): void {
    localStorage.setItem(this.tokenKey, token);
  }

  getToken(): string | null {
    return localStorage.getItem(this.tokenKey);
  }

  removeToken(): void {
    localStorage.removeItem(this.tokenKey);
  }

  isLoggedIn(): boolean {
    const token = this.getToken();

    if (!token) {
      return false; }

    try {  // Decode the payload from base64 and parse it as JSON to access the exp property. If the token is expired, remove it from localStorage and return false. Otherwise, return true.

      // Split the token into its three parts (header, payload, signature). 
      const parts = token.split('.');

      // If the token doesn't have exactly three parts or the payload is missing, remove the token invalid and return false.
      if (parts.length !== 3 || !parts[1]) {
        this.removeToken();
        return false; }

      //Convert Base64URL back to standard Base64 (Standard base64 encoding uses + and /, but JWT uses - and _ for URL safety. So we need to replace them back to + and / before decoding)
      const base64Payload = parts[1]
        .replace(/-/g, '+')
        .replace(/_/g, '/');

      // Restore missing `=` padding for base64 decoding. Base64 encoding requires that the length of the encoded string be a multiple of 4.
      const paddedPayload = base64Payload.padEnd(
          Math.ceil(base64Payload.length / 4) * 4,
          '=',  );

      // `atob` decodes Base64 string back into a raw JSON string
      const decodedPayload = atob(paddedPayload);
      // JSON.parse converts the JSON string into a JavaScript object, allowing us to access the exp property
      const payload = JSON.parse(decodedPayload) as JwtPayload;

      // Validate `exp` claim to ensure it actually exists, is a number, isnt NaN or Infinity
      if (typeof payload.exp !== 'number' || !Number.isFinite(payload.exp) ) {
        this.removeToken();
        return false; }

      // JWT exp timestamps are stored in Unix seconds, while JavaScript's Date.now() returns milliseconds. 
      // Multiplying payload.exp by 1000 puts both on the same scale so you can compare them. 
      // If the current time is past (or equal to) the expiration time, the token is removed and false is returned.
        const isExpired = Date.now() >= payload.exp * 1000;

      if (isExpired) {
        this.removeToken();
        return false; }

      return true;
    } 
    catch {
      this.removeToken();
      return false;
    }
  }
}
