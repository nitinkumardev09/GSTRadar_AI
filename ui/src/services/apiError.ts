/**
 * GSTRadar AI - Custom API Error Class
 * Provides structured error handling with HTTP status codes and user-friendly diagnostics.
 */

export class ApiError extends Error {
  public readonly status: number;
  public readonly statusText: string;
  public readonly details: any;
  public readonly isNetworkError: boolean;
  public readonly timestamp: string;

  constructor(message: string, status = 500, statusText = 'Internal Server Error', details?: any, isNetworkError = false) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.statusText = statusText;
    this.details = details;
    this.isNetworkError = isNetworkError;
    this.timestamp = new Date().toISOString();

    // Ensure proper prototype chain inheritance in TypeScript
    Object.setPrototypeOf(this, ApiError.prototype);
  }

  /**
   * Factory method to create an ApiError from a failed Fetch Response
   */
  static async fromResponse(response: Response, errorBody?: any): Promise<ApiError> {
    let message = `Request failed with status ${response.status} (${response.statusText})`;
    let details = errorBody;

    if (errorBody && typeof errorBody === 'object') {
      message = errorBody.message || errorBody.title || errorBody.error || message;
    }

    return new ApiError(message, response.status, response.statusText, details, false);
  }

  /**
   * Factory method for client-side connection failures
   */
  static fromNetworkError(err: any): ApiError {
    const message = err?.message || 'Network unreachable. Check if the local API server is active.';
    return new ApiError(message, 0, 'NETWORK_ERROR', err, true);
  }

  /**
   * Generates a user-facing notification string suitable for toasts/alerts
   */
  getUserFriendlyMessage(): string {
    if (this.isNetworkError) {
      return 'Unable to reach local GSTRadar API (http://localhost:5000). Working in offline fallback mode.';
    }
    switch (this.status) {
      case 400:
        return `Validation Notice: ${this.message}`;
      case 401:
        return 'Session expired or invalid credentials. Please sign in again.';
      case 403:
        return 'Access restricted: This action requires Chartered Accountant Partner privileges.';
      case 404:
        return `Record not found: ${this.message}`;
      case 409:
        return `Conflict: ${this.message}`;
      case 500:
        return `Server Processing Notice: ${this.message}`;
      default:
        return this.message;
    }
  }
}
