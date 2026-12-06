# Wishlist Backend — Frontend API & Implementation Guide

Base URL (local): `http://localhost:5080`
All request/response bodies are JSON. Property names are `camelCase`.
Protected endpoints require a Bearer JWT: `Authorization: Bearer <token>`.

> Route note: collection endpoints are registered with a trailing slash
> (`/api/products/`, `/api/admin/products/`). Call them **with** the trailing slash.

---

## 1. Data models (TypeScript)

```ts
export interface Product {
  id: string;            // GUID
  imageUrl: string;
  name: string;
  url: string;
  code: string;          // UPPERCASE alphanumeric, e.g. "KURTI101"
  createdAt: string;     // ISO-8601 UTC
  updatedAt: string | null;
}

export interface Paged<T> {
  items: T[];
  page: number;
  size: number;
  total: number;
  totalPages: number;
}

export interface ProductInput {
  imageUrl: string;
  name: string;
  url: string;
  code: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  refreshToken: string;
  refreshExpiresAt: string;
}

export interface RefreshResponse {
  token: string;
  expiresAt: string;
  refreshToken: string;     // rotated; store the new one
  refreshExpiresAt: string;
}

export interface BootstrapRequest {
  username: string;      // letters, digits, . _ -
  email: string;
  password: string;      // min 8 chars
}

// 400 validation error (FluentValidation)
export interface ValidationProblem {
  type?: string;
  title?: string;
  status?: number;
  errors: Record<string, string[]>;
}
```

---

## 2. Endpoint reference

### Public

#### `GET /api/products/`
List products, newest first. Optional code search.

| Param | Type | Default | Notes |
|---|---|---|---|
| `page` | number | 1 | 1-based |
| `size` | number | 20 | clamped to 1..100 |
| `code` | string | — | exact matches first, then partial |

- No `code`: ordered by `createdAt` DESC.
- With `code`: **exact (case-insensitive) matches first**, then **partial** (`contains`), each group `createdAt` DESC.

```http
GET /api/products/?page=1&size=20&code=KURTI
```

```jsonc
// 200
{
  "items": [
    { "id": "…", "imageUrl": "https://…", "name": "Kurti Set",
      "url": "https://…", "code": "KURTI101",
      "createdAt": "2026-12-01T10:00:00Z", "updatedAt": null }
  ],
  "page": 1, "size": 20, "total": 1, "totalPages": 1
}
```

#### `POST /api/admin/login`
```jsonc
// request
{ "username": "admin", "password": "secret" }
// 200
{ "token": "<jwt>", "expiresAt": "2026-12-06T08:00:00Z" }
// 401 on bad credentials / lockout
```

#### `POST /api/admin/forgot-password`
Always `202 Accepted` (no account enumeration). Sends a 6-digit OTP via Brevo email.
```jsonc
{ "username": "admin" }
```

#### `POST /api/admin/reset-password`
```jsonc
{ "username": "admin", "code": "123456", "newPassword": "new-secret" }
// 204 on success
// 400 { "message": "Invalid or expired code." }
```

#### `POST /api/admin/refresh`
Exchange a refresh token for a new access token. The refresh token is **rotated** (single-use).
```jsonc
// request
{ "refreshToken": "<refresh>" }
// 200
{ "token": "<new jwt>", "expiresAt": "…", "refreshToken": "<new refresh>", "refreshExpiresAt": "…" }
// 401 invalid/expired refresh token
```

#### `POST /api/admin/logout`
Revokes the refresh token.
```jsonc
{ "refreshToken": "<refresh>" }
// 204
```

### Admin (JWT required)

#### `POST /api/admin/bootstrap` — one-time, public
Creates the first admin. Works **only when no admin exists**; afterwards returns `409`.
```jsonc
// request
{ "username": "admin", "email": "admin@example.com", "password": "change-me-123" }
// 201 Created  (Location: /api/admin/bootstrap/<id>)
{ "id": "<guid>" }
// 400 validation problem
// 409 { "message": "Admin is already bootstrapped." }
```

#### `GET /api/admin/products/`
Same query/params as public list. Returns `Paged<Product>`.

#### `POST /api/admin/products/`
```jsonc
// request
{ "imageUrl": "https://…", "name": "Kurti Set", "url": "https://…", "code": "kurti101" }
// 201 Created  (Location: /api/admin/products/<id>)
{ "id": "…", "imageUrl": "…", "name": "Kurti Set", "url": "…",
  "code": "KURTI101", "createdAt": "…", "updatedAt": null }
// 400 validation problem
```

#### `POST /api/admin/products/import`
Bulk-insert products from a JSON array (max 500). All-or-nothing; single cache invalidation.
```jsonc
// request — array of ProductInput
[
  { "imageUrl": "https://…", "name": "Kurti Set", "url": "https://…", "code": "KURTI101" },
  { "imageUrl": "https://…", "name": "Saree",     "url": "https://…", "code": "SAREE202" }
]
// 201 Created
{ "count": 2, "items": [ { "id": "…", "code": "KURTI101", "…": "…" }, … ] }
// 400 validation problem  (errors keyed by array index, e.g. "1": ["Code must be alphanumeric."])
```

#### `PUT /api/admin/products/{id}`
Same body as create.
```jsonc
// 200 -> updated Product
// 400 validation problem
// 404 not found
```

#### `DELETE /api/admin/products/{id}`
```jsonc
// 204 No Content
// 404 not found
```

### Health
- `GET /health/live` → `200` (process alive)
- `GET /health/ready` → `200` when DB reachable & migrations applied, else `503`

---

## 3. Error shapes

| Status | When | Body |
|---|---|---|
| 400 | validation / bad reset code | `ValidationProblem` or `{ "message": "..." }` |
| 401 | missing/expired token or bad login | empty |
| 404 | product/admin route not found | empty |
| 503 | readiness failing | health payload |

---

## 4. Implementation guide

### 4.1 API client (fetch, no deps)

```ts
// src/api/client.ts
const BASE = import.meta.env.VITE_API_BASE ?? "http://localhost:5080";

let token: string | null = localStorage.getItem("wl_token");

export function setToken(t: string | null) {
  token = t;
  if (t) localStorage.setItem("wl_token", t);
  else localStorage.removeItem("wl_token");
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set("Content-Type", "application/json");
  if (token) headers.set("Authorization", `Bearer ${token}`);

  const res = await fetch(`${BASE}${path}`, { ...init, headers });

  if (res.status === 204) return undefined as T;

  if (res.status === 401) {
    setToken(null);
    // optionally redirect to /login
  }

  if (!res.ok) {
    const body = await res.json().catch(() => ({}));
    throw new ApiError(res.status, body);
  }

  return res.json() as Promise<T>;
}

export class ApiError extends Error {
  constructor(public status: number, public body: any) {
    super(body?.message ?? body?.title ?? `HTTP ${status}`);
  }
}
```

### 4.2 Typed endpoints

```ts
// src/api/wishlist.ts
import { api } from "./client";
import type { Product, ProductInput, Paged, LoginResponse } from "../types";

export const listProducts = (page = 1, size = 20, code?: string) => {
  const q = new URLSearchParams({ page: String(page), size: String(size) });
  if (code) q.set("code", code);
  return api<Paged<Product>>(`/api/products/?${q}`);
};

export const adminListProducts = (page = 1, size = 20, code?: string) => {
  const q = new URLSearchParams({ page: String(page), size: String(size) });
  if (code) q.set("code", code);
  return api<Paged<Product>>(`/api/admin/products/?${q}`);
};

export const bootstrap = (username: string, email: string, password: string) =>
  api<{ id: string }>("/api/admin/bootstrap", {
    method: "POST",
    body: JSON.stringify({ username, email, password }),
  });

export const login = (username: string, password: string) =>
  api<LoginResponse>("/api/admin/login", {
    method: "POST",
    body: JSON.stringify({ username, password }),
  });

export const refresh = (refreshToken: string) =>
  api<RefreshResponse>("/api/admin/refresh", {
    method: "POST",
    body: JSON.stringify({ refreshToken }),
  });

export const logout = (refreshToken: string) =>
  api<void>("/api/admin/logout", {
    method: "POST",
    body: JSON.stringify({ refreshToken }),
  });

export const forgotPassword = (username: string) =>
  api<void>("/api/admin/forgot-password", {
    method: "POST",
    body: JSON.stringify({ username }),
  });

export const resetPassword = (username: string, code: string, newPassword: string) =>
  api<void>("/api/admin/reset-password", {
    method: "POST",
    body: JSON.stringify({ username, code, newPassword }),
  });

export const createProduct = (input: ProductInput) =>
  api<Product>("/api/admin/products/", {
    method: "POST",
    body: JSON.stringify(input),
  });

export const importProducts = (inputs: ProductInput[]) =>
  api<{ count: number; items: Product[] }>("/api/admin/products/import", {
    method: "POST",
    body: JSON.stringify(inputs),
  });

export const updateProduct = (id: string, input: ProductInput) =>
  api<Product>(`/api/admin/products/${id}`, {
    method: "PUT",
    body: JSON.stringify(input),
  });

export const deleteProduct = (id: string) =>
  api<void>(`/api/admin/products/${id}`, { method: "DELETE" });
```

### 4.3 Product listing (public) — React

```tsx
import { useEffect, useState } from "react";
import { listProducts } from "../api/wishlist";
import type { Product } from "../types";

export function ProductList() {
  const [page, setPage] = useState(1);
  const [code, setCode] = useState("");
  const [data, setData] = useState<{ items: Product[]; totalPages: number } | null>(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    listProducts(page, 20, code || undefined)
      .then((r) => alive && setData(r))
      .finally(() => alive && setLoading(false));
    return () => { alive = false; };
  }, [page, code]);

  return (
    <div>
      <input
        placeholder="Search by code (e.g. KURTI101)"
        value={code}
        onChange={(e) => { setPage(1); setCode(e.target.value.toUpperCase()); }}
      />
      {loading && <p>Loading…</p>}
      <ul>
        {data?.items.map((p) => (
          <li key={p.id}>
            <img src={p.imageUrl} alt={p.name} width={80} />
            <a href={p.url} target="_blank" rel="noreferrer">{p.name}</a>
            <span> · {p.code}</span>
          </li>
        ))}
      </ul>
      <div>
        <button disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Prev</button>
        <span> {page} / {data?.totalPages ?? 1} </span>
        <button disabled={!data || page >= data.totalPages} onClick={() => setPage((p) => p + 1)}>Next</button>
      </div>
    </div>
  );
}
```

### 4.4 Admin auth + protected CRUD

```tsx
// Login — store both tokens
const r = await login(username, password);
setToken(r.token);                       // access token (Authorization header)
setRefreshToken(r.refreshToken);         // persisted (e.g. localStorage)

// Create
await createProduct({ imageUrl, name, url, code });   // code is uppercased server-side
// Update
await updateProduct(id, { imageUrl, name, url, code });
// Delete
await deleteProduct(id);
```

**Refresh flow:** access tokens are short-lived. On a `401`, call `refresh(refreshToken)`,
store the returned `token` + rotated `refreshToken`, then retry the original request once.
If refresh returns `401`, the session is truly expired — clear tokens and route to `/login`.
`logout(refreshToken)` revokes the refresh token server-side.

### 4.5 Optional: TanStack Query with cache invalidation

The backend bumps a cache generation on every write, so a simple
invalidate-on-mutation policy keeps the UI fresh:

```ts
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import * as api from "../api/wishlist";

export function useProducts(page: number, code?: string) {
  return useQuery({
    queryKey: ["products", page, code ?? ""],
    queryFn: () => api.listProducts(page, 20, code || undefined),
    staleTime: 60_000,
    placeholderData: (prev) => prev, // keep previous page while fetching
  });
}

export function useSaveProduct() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (v: { id?: string; input: api.ProductInput }) =>
      v.id ? api.updateProduct(v.id, v.input) : api.createProduct(v.input),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["products"] }),
  });
}
```

### 4.6 Search UX notes
- Normalize input to uppercase on the client for display, but the server is case-insensitive.
- Exact code (e.g. `KURTI101`) surfaces first; partial (`KURTI`) follows — no special client logic needed.
- Debounce the search box (~300 ms) to avoid a request per keystroke.

### 4.7 Security checklist
- Store the JWT in memory + `sessionStorage`/`localStorage` per your threat model; clear on `401`.
- Never log tokens or OTP codes.
- OTP is 6 digits, valid ~10 minutes, single-use; show "check your email" after `forgot-password`.
- Enforce `code` as alphanumeric, max 32 chars in the form; server validates too.

---

## 5. Quickstart checklist
1. Set `VITE_API_BASE` (default `http://localhost:5080`).
2. Copy `client.ts`, `wishlist.ts`, `types.ts`.
3. First run: `POST /api/admin/bootstrap` to create the initial admin (one-time).
4. Public page: `ProductList` with search + pagination.
5. Admin: login → store access + refresh tokens → on 401 refresh & retry → CRUD → logout on refresh failure.
6. Handle `400` validation (`errors` map) inline on the form.