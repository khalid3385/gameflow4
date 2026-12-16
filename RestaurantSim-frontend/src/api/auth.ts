
import { apiRequest } from "./client";

export type AuthUser = {
  id: string;
  userName: string | null;
  email: string | null;
};

export type Credentials = {
  email: string;
  password: string;
};

// POST: stuur de ingevulde gegevens om een account aan te maken.
export function register(data: Credentials) {
  return apiRequest("/auth/register", { method: "POST", body: data });
}

// POST: stuur de inloggegevens om een sessie te starten.
export function login(data: Credentials) {
  return apiRequest("/auth/login?useCookies=true", { method: "POST", body: data });
}

// GET: vraag welke gebruiker bij de huidige sessie hoort.
export function getMe(): Promise<AuthUser> {
  return apiRequest("/auth/me");
}

// POST: beëindig de sessie.
export function logout() {
  return apiRequest("/auth/logout", { method: "POST" });
}
