import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import "./index.css";
import RootLayout from "./comps/root/RootLayout.tsx";
import JoinSession from "./comps/pages/joinSession/JoinSession.tsx";
import { createBrowserRouter, RouterProvider } from "react-router";

import { AuthProvider } from "./auth/AuthContext.js";
import Login from "./comps/pages/Login.tsx";
import SignUp from "./comps/pages/SignUp.tsx";
import Home from "./comps/pages/Home.tsx";
import PageNotFound from "./comps/pages/PageNotFound.tsx";
import TeamRolesPage from "./comps/pages/TeamRolesPage";
import CreateSession from "./comps/pages/createSession/CreateSession.tsx";
import { AppRoute } from "./comps/root/AppRoute.tsx";
import SessionLayout from "./comps/root/SessionLayout.tsx";
import RestaurantProfielen from "./Components/RestaurantProfielen/RestaurantProfielen.tsx";
import Dashboard from "./comps/pages/dashboard/Dashboard.tsx";
import HostDashboard from "./comps/pages/dashboard/HostDashboard.tsx";
import FinalResults from "./comps/pages/dashboard/FinalResults.tsx";

const router = createBrowserRouter([
  {
    path: "/",
    element: <RootLayout />,
    children: [
      // Openbare pagina's
      { index: true, element: <Home /> },
      { path: "join", element: <JoinSession /> },
      {
        path: "preview/roles",
        element: (
          <div className="m-10 w-full">
            <TeamRolesPage teamName="Preview Team" memberCount={6} />
          </div>
        ),
      },

      { path: "preview/profielen", element: <RestaurantProfielen /> },
      { path: "preview/dashboard", element: <Dashboard /> },
      { path: "preview/host-dashboard", element: <HostDashboard /> },
      { path: "preview/final-results", element: <FinalResults /> },

      // Alleen voor uitgelogde gebruikers
      {
        element: <AppRoute protectedRoute={false} />,
        children: [
          { path: "login", element: <Login /> },
          { path: "signup", element: <SignUp /> },
        ],
      },

      // Alleen voor ingelogde gebruikers
      {
        element: <AppRoute protectedRoute={true} />,
        children: [
          {
            path: "create",
            element: <CreateSession />,
            hydrateFallbackElement: (
              <p className="m-10" role="status">
                Checking your login...
              </p>
            ),
            errorElement: (
              <p className="m-10" role="alert">
                Could not verify your login. Refresh the page to try again.
              </p>
            ),
          },
          {
            path: "host-dashboard/:sessionId",
            element: <HostDashboard />,
          },
        ],
      },

      // Sessiepagina's
      {
        path: "session/:sessionId",
        element: <SessionLayout />,
        children: [
          {
            path: "profielen",
            element: <RestaurantProfielen />,
          },
          {
            path: "roles",
            element: (
              <div className="m-10 w-full">
                <TeamRolesPage teamName="Team" memberCount={null} />
              </div>
            ),
          },
        ],
      },

      { path: "*", element: <PageNotFound /> },
    ],
  },
]);

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <AuthProvider>
      <RouterProvider router={router} />
    </AuthProvider>
  </StrictMode>,
);
