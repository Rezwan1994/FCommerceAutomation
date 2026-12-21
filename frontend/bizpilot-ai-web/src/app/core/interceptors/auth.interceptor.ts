import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';

const PUBLIC_AUTH_PATHS = [
  '/api/v1/auth/login',
  '/api/v1/auth/register',
  '/api/v1/auth/refresh',
  '/api/v1/auth/forgot-password'
];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const token = auth.accessToken;
  const isApiRequest = req.url.startsWith('/api');
  const isPublicAuthRequest = PUBLIC_AUTH_PATHS.some((path) => req.url.includes(path));

  const authReq = token && isApiRequest && !isPublicAuthRequest
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authReq).pipe(
    catchError((err) => {
      const alreadyRetried = req.headers.has('X-Auth-Retry');
      if (err.status === 401 && isApiRequest && !isPublicAuthRequest && !alreadyRetried) {
        if (!auth.refreshToken) {
          auth.logout();
          return throwError(() => err);
        }

        return auth.refreshAccessToken().pipe(
          switchMap((refreshed) => {
            const retriedReq = req.clone({
              setHeaders: {
                Authorization: `Bearer ${refreshed.accessToken}`,
                'X-Auth-Retry': '1'
              }
            });
            return next(retriedReq);
          })
        );
      }

      return throwError(() => err);
    })
  );
};
