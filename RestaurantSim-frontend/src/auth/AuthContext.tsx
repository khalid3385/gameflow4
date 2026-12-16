import { createContext, useContext, useEffect, useState } from "react";
import type { ReactNode } from "react";
import * as authApi from "../api/auth";
import type { AuthUser, Credentials } from "../api/auth";
import { ApiError } from "../api/client";

type AuthStatus = "loading" | "ready";

interface AuthContextType {
  user: AuthUser | null;
  authStatus: AuthStatus;
  loading: boolean;
  isLoggedIn: boolean;
  login: (credentials: Credentials) => Promise<void>;
  logout: () => Promise<void>;
  refreshUser: () => Promise<void>;
}

// Maak één context waarin de pagina’s de gebruiker en sessiefuncties delen.
const AuthContext = createContext<AuthContextType | null>(null);

// Lees de gegevens uit de dichtstbijzijnde AuthProvider.
export const useAuth = () => {
  const context = useContext(AuthContext);

  if (context === null) {
    throw new Error("useAuth moet binnen een AuthProvider worden gebruikt");
  }

  return context;
};

export function AuthProvider({ children }: { children: ReactNode }) {
  // Begin zonder gebruiker en wacht tot de sessie is gecontroleerd.
  const [user, setUser] = useState<AuthUser | null>(null);
  const [authStatus, setAuthStatus] = useState<AuthStatus>("loading");

  // Vraag de sessie op. Bewaar de gebruiker bij succes, wis hem bij een fout en rond de laadstatus altijd af.
  async function refreshUser() {
    try {
      const current = await authApi.getMe();
      setUser(current);
    } catch (error) {
      if (!(error instanceof ApiError && error.status === 401)) {
        console.error("Aanmeldstatus ophalen mislukt", error);
      }

      setUser(null);
    } finally {
      setAuthStatus("ready");
    }
  }

  // Controleer de sessie wanneer de provider wordt gemount.
  useEffect(() => {
    refreshUser();
  }, []);

  // Meld aan en vraag daarna de actuele gebruiker op.
  async function login(credentials: Credentials) {
    await authApi.login(credentials);
    await refreshUser();
  }

  // Beëindig de sessie en wis daarna de gebruiker uit React-state.
  async function logout() {
    await authApi.logout();
    setUser(null);
  }

  // Geef de sessiegegevens en functies door aan alle onderliggende componenten.
  return (
    <AuthContext.Provider
      value={{
        user,
        authStatus,
        loading: authStatus === "loading",
        isLoggedIn: user !== null,
        login,
        logout,
        refreshUser,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}
