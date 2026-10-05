/**
 * GSTRadar AI - Core HTTP Client
 * Modular, typed API client with token management and standardized ApiError dispatching.
 */

import { ApiError } from './apiError';
import { currentConfig } from '../config/env';

export interface RequestOptions extends RequestInit {
  params?: Record<string, any>;
  skipAuth?: boolean;
}

export class ApiClient {
  private baseUrl: string;
  private token: string | null = null;

  constructor(baseUrl?: string) {
    this.baseUrl = baseUrl || currentConfig.apiUrl;
    
    // Attempt to restore persistent session token
    if (typeof localStorage !== 'undefined') {
      this.token = localStorage.getItem('gstradar_auth_token');
    }
  }

  public setBaseUrl(url: string): void {
    this.baseUrl = url;
  }

  public getBaseUrl(): string {
    return this.baseUrl;
  }

  public setToken(token: string | null): void {
    this.token = token;
    if (typeof localStorage !== 'undefined') {
      if (token) {
        localStorage.setItem('gstradar_auth_token', token);
      } else {
        localStorage.removeItem('gstradar_auth_token');
      }
    }
  }

  public getToken(): string | null {
    return this.token;
  }

  /**
   * Primary HTTP request dispatcher
   */
  public async request<T = any>(endpoint: string, options: RequestOptions = {}): Promise<T> {
    let url = endpoint.startsWith('http://') || endpoint.startsWith('https://')
      ? endpoint
      : `${this.baseUrl}${endpoint.startsWith('/') ? '' : '/'}${endpoint}`;

    if (options.params) {
      const searchParams = new URLSearchParams();
      Object.entries(options.params).forEach(([key, val]) => {
        if (val !== undefined && val !== null) {
          searchParams.append(key, String(val));
        }
      });
      const queryString = searchParams.toString();
      if (queryString) {
        url += (url.includes('?') ? '&' : '?') + queryString;
      }
    }

    const headers = new Headers(options.headers || {});

    // Inject JSON content-type if not multipart
    if (!(options.body instanceof FormData) && !headers.has('Content-Type')) {
      headers.set('Content-Type', 'application/json');
    }

    // Inject Bearer token if available
    if (this.token && !options.skipAuth && !headers.has('Authorization')) {
      headers.set('Authorization', `Bearer ${this.token}`);
    }

    const fetchConfig: RequestInit = {
      ...options,
      headers
    };

    let response: Response;
    try {
      response = await fetch(url, fetchConfig);
    } catch (networkErr: any) {
      throw ApiError.fromNetworkError(networkErr);
    }

    // Parse response body
    let data: any = null;
    const contentType = response.headers.get('content-type') || '';
    if (contentType.includes('application/json')) {
      try {
        data = await response.json();
      } catch {
        data = null;
      }
    } else {
      try {
        data = await response.text();
      } catch {
        data = null;
      }
    }

    if (!response.ok) {
      throw await ApiError.fromResponse(response, data);
    }

    return data as T;
  }

  /**
   * HTTP GET convenience method
   */
  public get<T = any>(endpoint: string, params?: Record<string, any>, options?: RequestOptions): Promise<T> {
    return this.request<T>(endpoint, {
      method: 'GET',
      params,
      ...options
    });
  }

  /**
   * HTTP POST convenience method
   */
  public post<T = any>(endpoint: string, body?: any, options?: RequestOptions): Promise<T> {
    const isFormData = body instanceof FormData;
    return this.request<T>(endpoint, {
      method: 'POST',
      body: isFormData ? body : JSON.stringify(body),
      ...options
    });
  }

  /**
   * HTTP PUT convenience method
   */
  public put<T = any>(endpoint: string, body?: any, options?: RequestOptions): Promise<T> {
    const isFormData = body instanceof FormData;
    return this.request<T>(endpoint, {
      method: 'PUT',
      body: isFormData ? body : JSON.stringify(body),
      ...options
    });
  }

  /**
   * HTTP DELETE convenience method
   */
  public delete<T = any>(endpoint: string, options?: RequestOptions): Promise<T> {
    return this.request<T>(endpoint, {
      method: 'DELETE',
      ...options
    });
  }

  /**
   * Multipart Form-Data upload method (for receipts & camera images)
   */
  public postFormData<T = any>(endpoint: string, formData: FormData, options?: RequestOptions): Promise<T> {
    return this.request<T>(endpoint, {
      method: 'POST',
      body: formData,
      ...options
    });
  }
}

// Export singleton instance for standard app usage
export const apiClient = new ApiClient();
