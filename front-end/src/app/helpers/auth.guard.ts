import { Injectable } from '@angular/core';
import { Router, CanActivate, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';

import { AccountService } from '../services';

/**
 * Blocks navigation when there is no stored session and redirects to login with `returnUrl`.
 * Uses `AccountService.isLoggedIn()`, which checks for a non-empty JWT string only — not the `exp` claim.
 * Expired tokens may still pass the guard until an API call returns `401`/`403` and `ErrorInterceptor` logs out.
 * See `docs/faq.md` (session expired) and `docs/client-server-auth.md` (hardening ideas).
 */
@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
    constructor(
        private router: Router,
        private accountService: AccountService
    ) {}

    canActivate(route: ActivatedRouteSnapshot, state: RouterStateSnapshot) {
        if (this.accountService.isLoggedIn()) {
            // authorised so return true
            return true;
        }

        // not logged in so redirect to login page with the return url
        this.router.navigate(['/account/login'], { queryParams: { returnUrl: state.url }});
        return false;
    }
}
