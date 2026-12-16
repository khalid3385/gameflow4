
// Bewaar naast de fouttekst ook de HTTP-status en eventuele fouten per veld.
export class ApiError extends Error {
  status: number;
  errors: Record<string, string[]>;

  constructor(
    message: string,
    status: number,
    errors: Record<string, string[]> = {}
  ) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.errors = errors;
  }
}

type ApiRequestOptions = Omit<RequestInit, "body"> & {
  body?: unknown;
};

export async function apiRequest(
  path: string,
  { body, ...options }: ApiRequestOptions = {}
) {
  // Neem opties zoals het abortsignaal over. Laat cookies toe en zet een opgegeven body om naar JSON.
  const headers = new Headers(options.headers);

  // Alleen als er een body is, geven we standaard JSON als formaat mee.
  if (body !== undefined && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const request: RequestInit = {
    ...options,
    credentials: "include",
    headers
  };

  if (body !== undefined) {
    request.body = JSON.stringify(body);
  }

  // Stuur het verzoek naar het opgegeven pad.
  const result = await fetch(path, request);

  // Bij een mislukte HTTP-respons: lees de foutdetails, kies een terugvaltekst en geef de fout door aan React.
  if (!result.ok) {
    const details = await result.json().catch(() => ({}));

    const messages: Record<number, string> = {
      400: "Controleer de invoer.",
      401: "Niet ingelogd.",
      403: "Onvoldoende rechten.",
      404: "Niet gevonden.",
      409: "Dit bestaat al."
    };

    const message =
      details.message ?? messages[result.status] ?? `HTTP ${result.status}`;

    throw new ApiError(message, result.status, details.errors);
  }

  // Bij 204: geef null terug omdat er geen body is. Lees bij ander succes de JSON-body.
  if (result.status === 204) {
    return null;
  }

  const text = await result.text();
  return text ? JSON.parse(text) : result;
}
