import { HttpInterceptorFn } from '@angular/common/http';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const cloned = req.clone({
    withCredentials: true,
    setHeaders: req.url.includes('/api/') && !['GET', 'HEAD'].includes(req.method) ? { 'X-KSC-Request': '1' } : {},
  });
  return next(cloned);
};
