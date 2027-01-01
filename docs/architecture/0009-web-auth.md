# Web authentication

- Browser clients use `/api/auth/web/*` endpoints. Login and registration issue HttpOnly, Secure, SameSite=Strict refresh and CSRF cookies scoped to `/api/auth/web`; mobile clients keep the JSON refresh-token endpoints.
- The web access token lives only in memory. Refresh and logout require the `X-CSRF-Token` header matching the CSRF cookie; `/api/auth/web/csrf` returns the current token for the browser session.
- CORS allows only configured origins, GET/POST/PUT/DELETE, and the headers the app uses, with credentials.
