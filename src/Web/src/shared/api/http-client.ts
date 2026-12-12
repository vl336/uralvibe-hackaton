import type { ZodType } from 'zod';

export type ValidationErrors = Record<string, string[]>;

type ProblemDetailsPayload = {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
  errors?: ValidationErrors;
};

export class ApiError extends Error {
  readonly status: number;
  readonly code?: string;
  readonly title?: string;
  readonly detail?: string;
  readonly errors?: ValidationErrors;

  constructor(
    message: string,
    options: {
      status: number;
      code?: string;
      title?: string;
      detail?: string;
      errors?: ValidationErrors;
    },
  ) {
    super(message);
    this.name = 'ApiError';
    this.status = options.status;
    this.code = options.code;
    this.title = options.title;
    this.detail = options.detail;
    this.errors = options.errors;
  }
}

type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  accessToken?: string | null;
  signal?: AbortSignal;
};

type JsonRequestOptions<T> = RequestOptions & {
  schema: ZodType<T>;
};

export async function parseErrorResponse(response: Response): Promise<ApiError> {
  const contentType = response.headers.get('content-type') ?? '';
  if (contentType.includes('json')) {
    try {
      const payload = (await response.json()) as ProblemDetailsPayload;
      const message =
        payload.detail ?? payload.title ?? `Ошибка запроса (${response.status})`;
      return new ApiError(message, {
        status: payload.status ?? response.status,
        code: payload.code,
        title: payload.title,
        detail: payload.detail,
        errors: payload.errors,
      });
    } catch {
      // Fallback to status-based error if JSON body is malformed.
    }
  }

  return new ApiError(`Ошибка запроса (${response.status})`, {
    status: response.status,
  });
}

async function sendRequest(url: string, options: RequestOptions = {}): Promise<Response> {
  const headers = new Headers();
  headers.set('Accept', 'application/json');

  let body: string | undefined;
  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
    body = JSON.stringify(options.body);
  }

  if (options.accessToken) {
    headers.set('Authorization', `Bearer ${options.accessToken}`);
  }

  const response = await fetch(url, {
    method: options.method ?? 'GET',
    headers,
    body,
    credentials: 'include',
    signal: options.signal,
  });

  if (!response.ok) {
    throw await parseErrorResponse(response);
  }

  return response;
}

export async function requestJson<T>(
  url: string,
  options: JsonRequestOptions<T>,
): Promise<T> {
  const response = await sendRequest(url, options);
  const data: unknown = await response.json();
  return options.schema.parse(data);
}

export async function requestVoid(
  url: string,
  options: RequestOptions = {},
): Promise<void> {
  await sendRequest(url, options);
}
