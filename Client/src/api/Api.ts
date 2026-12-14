/* eslint-disable */
/* tslint:disable */
// @ts-nocheck
/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

export interface CreateEmployeeRequest {
  /**
   * @minLength 0
   * @maxLength 100
   */
  firstName: string;
  /**
   * @minLength 0
   * @maxLength 100
   */
  lastName: string;
  /**
   * @minLength 0
   * @maxLength 255
   */
  email: string;
  username: string;
  password: string;
  /** @format date */
  employmentStartDate?: string;
  /** @format date */
  employmentEndDate?: null | string;
  isHourlyPaid?: boolean;
  employmentEndReason?: null | number;
}

export interface CreateHolidayAccountRequest {
  /** @format uuid */
  employeeId: string;
  accountType: HolidayAccountType;
  /**
   * @format double
   * @min 0
   * @max 1000
   * @pattern ^-?(?:0|[1-9]\d*)(?:\.\d+)?$
   */
  balance?: number | string;
  /** @format date */
  earningPeriodStart: string;
  /** @format date */
  earningPeriodEnd: string;
  /** @format date */
  usagePeriodStart: string;
  /** @format date */
  usagePeriodEnd: string;
}

export interface CreateHolidayRequest {
  /** @format uuid */
  employeeId: string;
  accountType: HolidayAccountType;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
}

export interface EmployeeResponse {
  /** @format uuid */
  employeeId?: string;
  firstName?: string;
  lastName?: string;
  email?: string;
  /** @format date */
  employmentStartDate?: string;
  /** @format date */
  employmentEndDate?: null | string;
  isHourlyPaid?: boolean;
  employmentEndReason?: null | number;
}

export interface HolidayAccount {
  /** @format uuid */
  holidayAccountId?: string;
  /** @format uuid */
  employeeId?: string;
  accountType?: HolidayAccountType;
  /**
   * @format double
   * @pattern ^-?(?:0|[1-9]\d*)(?:\.\d+)?$
   */
  balance?: number | string;
  /** @format date */
  earningPeriodStart?: string;
  /** @format date */
  earningPeriodEnd?: string;
  /** @format date */
  usagePeriodStart?: string;
  /** @format date */
  usagePeriodEnd?: string;
}

export type HolidayAccountType = number;

export interface HolidayRequestResponse {
  /** @format uuid */
  holidayRequestId?: string;
  /** @format uuid */
  employeeId?: string;
  accountType?: HolidayAccountType;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  /** @format date-time */
  submittedAt?: string;
  status?: HolidayRequestStatus;
  /** @format uuid */
  reviewedByEmployeeId?: null | string;
  /** @format date-time */
  reviewedAt?: null | string;
  decisionComment?: null | string;
}

export type HolidayRequestStatus = number;

export interface ReviewHolidayRequest {
  /** @format uuid */
  reviewedByEmployeeId: string;
  /**
   * @minLength 0
   * @maxLength 500
   */
  decisionComment?: null | string;
}

export type QueryParamsType = Record<string | number, any>;
export type ResponseFormat = keyof Omit<Body, "body" | "bodyUsed">;

export interface FullRequestParams extends Omit<RequestInit, "body"> {
  /** set parameter to `true` for call `securityWorker` for this request */
  secure?: boolean;
  /** request path */
  path: string;
  /** content type of request body */
  type?: ContentType;
  /** query params */
  query?: QueryParamsType;
  /** format of response (i.e. response.json() -> format: "json") */
  format?: ResponseFormat;
  /** request body */
  body?: unknown;
  /** base url */
  baseUrl?: string;
  /** request cancellation token */
  cancelToken?: CancelToken;
}

export type RequestParams = Omit<
  FullRequestParams,
  "body" | "method" | "query" | "path"
>;

export interface ApiConfig<SecurityDataType = unknown> {
  baseUrl?: string;
  baseApiParams?: Omit<RequestParams, "baseUrl" | "cancelToken" | "signal">;
  securityWorker?: (
    securityData: SecurityDataType | null,
  ) => Promise<RequestParams | void> | RequestParams | void;
  customFetch?: typeof fetch;
}

export interface HttpResponse<D extends unknown, E extends unknown = unknown>
  extends Response {
  data: D;
  error: E;
}

type CancelToken = Symbol | string | number;

export enum ContentType {
  Json = "application/json",
  JsonApi = "application/vnd.api+json",
  FormData = "multipart/form-data",
  UrlEncoded = "application/x-www-form-urlencoded",
  Text = "text/plain",
}

export class HttpClient<SecurityDataType = unknown> {
  public baseUrl: string = "http://localhost:5091/";
  private securityData: SecurityDataType | null = null;
  private securityWorker?: ApiConfig<SecurityDataType>["securityWorker"];
  private abortControllers = new Map<CancelToken, AbortController>();
  private customFetch = (...fetchParams: Parameters<typeof fetch>) =>
    fetch(...fetchParams);

  private baseApiParams: RequestParams = {
    credentials: "same-origin",
    headers: {},
    redirect: "follow",
    referrerPolicy: "no-referrer",
  };

  constructor(apiConfig: ApiConfig<SecurityDataType> = {}) {
    Object.assign(this, apiConfig);
  }

  public setSecurityData = (data: SecurityDataType | null) => {
    this.securityData = data;
  };

  protected encodeQueryParam(key: string, value: any) {
    const encodedKey = encodeURIComponent(key);
    return `${encodedKey}=${encodeURIComponent(typeof value === "number" ? value : `${value}`)}`;
  }

  protected addQueryParam(query: QueryParamsType, key: string) {
    return this.encodeQueryParam(key, query[key]);
  }

  protected addArrayQueryParam(query: QueryParamsType, key: string) {
    const value = query[key];
    return value.map((v: any) => this.encodeQueryParam(key, v)).join("&");
  }

  protected toQueryString(rawQuery?: QueryParamsType): string {
    const query = rawQuery || {};
    const keys = Object.keys(query).filter(
      (key) => "undefined" !== typeof query[key],
    );
    return keys
      .map((key) =>
        Array.isArray(query[key])
          ? this.addArrayQueryParam(query, key)
          : this.addQueryParam(query, key),
      )
      .join("&");
  }

  protected addQueryParams(rawQuery?: QueryParamsType): string {
    const queryString = this.toQueryString(rawQuery);
    return queryString ? `?${queryString}` : "";
  }

  private contentFormatters: Record<ContentType, (input: any) => any> = {
    [ContentType.Json]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.JsonApi]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.Text]: (input: any) =>
      input !== null && typeof input !== "string"
        ? JSON.stringify(input)
        : input,
    [ContentType.FormData]: (input: any) => {
      if (input instanceof FormData) {
        return input;
      }

      return Object.keys(input || {}).reduce((formData, key) => {
        const property = input[key];
        formData.append(
          key,
          property instanceof Blob
            ? property
            : typeof property === "object" && property !== null
              ? JSON.stringify(property)
              : `${property}`,
        );
        return formData;
      }, new FormData());
    },
    [ContentType.UrlEncoded]: (input: any) => this.toQueryString(input),
  };

  protected mergeRequestParams(
    params1: RequestParams,
    params2?: RequestParams,
  ): RequestParams {
    return {
      ...this.baseApiParams,
      ...params1,
      ...(params2 || {}),
      headers: {
        ...(this.baseApiParams.headers || {}),
        ...(params1.headers || {}),
        ...((params2 && params2.headers) || {}),
      },
    };
  }

  protected createAbortSignal = (
    cancelToken: CancelToken,
  ): AbortSignal | undefined => {
    if (this.abortControllers.has(cancelToken)) {
      const abortController = this.abortControllers.get(cancelToken);
      if (abortController) {
        return abortController.signal;
      }
      return void 0;
    }

    const abortController = new AbortController();
    this.abortControllers.set(cancelToken, abortController);
    return abortController.signal;
  };

  public abortRequest = (cancelToken: CancelToken) => {
    const abortController = this.abortControllers.get(cancelToken);

    if (abortController) {
      abortController.abort();
      this.abortControllers.delete(cancelToken);
    }
  };

  public request = async <T = any, E = any>({
    body,
    secure,
    path,
    type,
    query,
    format,
    baseUrl,
    cancelToken,
    ...params
  }: FullRequestParams): Promise<HttpResponse<T, E>> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.baseApiParams.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const queryString = query && this.toQueryString(query);
    const payloadFormatter = this.contentFormatters[type || ContentType.Json];
    const responseFormat = format || requestParams.format;

    return this.customFetch(
      `${baseUrl || this.baseUrl || ""}${path}${queryString ? `?${queryString}` : ""}`,
      {
        ...requestParams,
        headers: {
          ...(requestParams.headers || {}),
          ...(type && type !== ContentType.FormData
            ? { "Content-Type": type }
            : {}),
        },
        signal:
          (cancelToken
            ? this.createAbortSignal(cancelToken)
            : requestParams.signal) || null,
        body:
          typeof body === "undefined" || body === null
            ? null
            : payloadFormatter(body),
      },
    ).then(async (response) => {
      const r = response as HttpResponse<T, E>;
      r.data = null as unknown as T;
      r.error = null as unknown as E;

      const responseToParse = responseFormat ? response.clone() : response;
      const data = !responseFormat
        ? r
        : await responseToParse[responseFormat]()
            .then((data) => {
              if (r.ok) {
                r.data = data;
              } else {
                r.error = data;
              }
              return r;
            })
            .catch((e) => {
              r.error = e;
              return r;
            });

      if (cancelToken) {
        this.abortControllers.delete(cancelToken);
      }

      if (!response.ok) throw data;
      return data;
    });
  };
}

/**
 * @title Api | v1
 * @version 1.0.0
 * @baseUrl http://localhost:5091/
 */
export class Api<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  databaseTest = {
    /**
     * No description
     *
     * @tags Api
     * @name DatabaseTest
     * @request GET:/database-test
     */
    databaseTest: (params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/database-test`,
        method: "GET",
        ...params,
      }),
  };
  api = {
    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesList
     * @request GET:/api/Employees
     */
    employeesList: (params: RequestParams = {}) =>
      this.request<EmployeeResponse[], any>({
        path: `/api/Employees`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesCreate
     * @request POST:/api/Employees
     */
    employeesCreate: (
      data: CreateEmployeeRequest,
      params: RequestParams = {},
    ) =>
      this.request<EmployeeResponse, any>({
        path: `/api/Employees`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesDetail
     * @request GET:/api/Employees/{id}
     */
    employeesDetail: (id: string, params: RequestParams = {}) =>
      this.request<EmployeeResponse, any>({
        path: `/api/Employees/${id}`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayAccounts
     * @name HolidayAccountsEmployeeDetail
     * @request GET:/api/HolidayAccounts/employee/{employeeId}
     */
    holidayAccountsEmployeeDetail: (
      employeeId: string,
      params: RequestParams = {},
    ) =>
      this.request<HolidayAccount[], any>({
        path: `/api/HolidayAccounts/employee/${employeeId}`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayAccounts
     * @name HolidayAccountsCreate
     * @request POST:/api/HolidayAccounts
     */
    holidayAccountsCreate: (
      data: CreateHolidayAccountRequest,
      params: RequestParams = {},
    ) =>
      this.request<HolidayAccount, any>({
        path: `/api/HolidayAccounts`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsList
     * @request GET:/api/HolidayRequests
     */
    holidayRequestsList: (params: RequestParams = {}) =>
      this.request<HolidayRequestResponse[], any>({
        path: `/api/HolidayRequests`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsCreate
     * @request POST:/api/HolidayRequests
     */
    holidayRequestsCreate: (
      data: CreateHolidayRequest,
      params: RequestParams = {},
    ) =>
      this.request<HolidayRequestResponse, any>({
        path: `/api/HolidayRequests`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsDetail
     * @request GET:/api/HolidayRequests/{id}
     */
    holidayRequestsDetail: (id: string, params: RequestParams = {}) =>
      this.request<HolidayRequestResponse, any>({
        path: `/api/HolidayRequests/${id}`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsEmployeeDetail
     * @request GET:/api/HolidayRequests/employee/{employeeId}
     */
    holidayRequestsEmployeeDetail: (
      employeeId: string,
      params: RequestParams = {},
    ) =>
      this.request<HolidayRequestResponse[], any>({
        path: `/api/HolidayRequests/employee/${employeeId}`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsApproveUpdate
     * @request PUT:/api/HolidayRequests/{id}/approve
     */
    holidayRequestsApproveUpdate: (
      id: string,
      data: ReviewHolidayRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/api/HolidayRequests/${id}/approve`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsRejectUpdate
     * @request PUT:/api/HolidayRequests/{id}/reject
     */
    holidayRequestsRejectUpdate: (
      id: string,
      data: ReviewHolidayRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/api/HolidayRequests/${id}/reject`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsCancelUpdate
     * @request PUT:/api/HolidayRequests/{id}/cancel
     */
    holidayRequestsCancelUpdate: (id: string, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/api/HolidayRequests/${id}/cancel`,
        method: "PUT",
        ...params,
      }),
  };
}
