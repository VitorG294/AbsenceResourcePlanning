
import { test, expect, type Page } from "@playwright/test";

const ACCOUNTING_USERNAME = "accounting";
const ACCOUNTING_PASSWORD = "GitHubActionsAccountingPassword2026!";
const API_URL = "http://localhost:5091";
const SESSION_STORAGE_KEY = "absence-resource-planning-session";

interface AuthSession {
    token: string;
    employeeId: string;
}

async function login(page: Page): Promise<void> {
    await page.goto("/");

    await page.getByLabel("Username").fill(ACCOUNTING_USERNAME);
    await page.getByLabel("Password").fill(ACCOUNTING_PASSWORD);

    await page.getByRole("button", { name: "Login" }).click();

    await expect(
        page.getByRole("heading", { name: "Dashboard" })
    ).toBeVisible();
}

async function getAuthSession(page: Page): Promise<AuthSession> {
    return page.evaluate((storageKey) => {
        const storedSession = localStorage.getItem(storageKey);

        if (!storedSession) {
            throw new Error("The authenticated session was not found.");
        }

        const session = JSON.parse(storedSession) as AuthSession;

        if (!session.token || !session.employeeId) {
            throw new Error("The authenticated session is incomplete.");
        }

        return session;
    }, SESSION_STORAGE_KEY);
}

test("dashboard loads successfully", async ({ page }) => {
    await login(page);

    await expect(
        page.getByRole("heading", { name: "Absence Resource Planning" })
    ).toBeVisible();

    await expect(
        page.getByRole("heading", { name: "Dashboard" })
    ).toBeVisible();

    await expect(
        page.getByText("Welcome to the Absence Resource Planning System.")
    ).toBeVisible();
});

test("first-time setup creates the Accounting account with its token", async ({
    page
}) => {
    let receivedToken: string | undefined;
    let receivedBody: string | null = null;

    await page.route("**/api/auth/bootstrap-status", route =>
        route.fulfill({
            status: 200,
            contentType: "application/json",
            body: JSON.stringify({ canBootstrap: true })
        })
    );

    await page.route("**/api/auth/bootstrap-accounting", async route => {
        receivedToken =
            await route.request().headerValue("X-Bootstrap-Token") ?? undefined;
        receivedBody = route.request().postData();

        await route.fulfill({
            status: 200,
            contentType: "application/json",
            body: JSON.stringify({
                message: "Accounting account created successfully."
            })
        });
    });

    await page.goto("/");
    await page.getByRole("button", { name: "First-time setup" }).click();
    await page.getByLabel("First Name").fill("Accounting");
    await page.getByLabel("Last Name").fill("Administrator");
    await page.getByLabel("Email").fill("accounting@example.com");
    await page.getByLabel("Employment Start Date").fill("2026-01-01");
    await page.getByLabel("Username").fill("accounting");
    await page.getByLabel("Password").fill(
        "AccountingBootstrapPassword2026!"
    );
    await page.getByLabel("Bootstrap Token").fill("bootstrap-test-token");
    await page.getByRole("button", {
        name: "Create Accounting Account"
    }).click();

    await expect(
        page.getByText(
            "Account created. Remove Bootstrap__Token from Railway Variables, then sign in."
        )
    ).toBeVisible();
    await expect(
        page.getByRole("button", { name: "First-time setup" })
    ).toHaveCount(0);

    expect(receivedToken).toBe("bootstrap-test-token");
    expect(JSON.parse(receivedBody ?? "{}")).toMatchObject({
        firstName: "Accounting",
        lastName: "Administrator",
        username: "accounting",
        employmentStartDate: "2026-01-01",
        isHourlyPaid: false
    });
});

test("navigation opens the Employees page", async ({ page }) => {
    await login(page);

    await page.getByRole("link", { name: "Employees" }).click();

    await expect(
        page.getByRole("heading", { name: "Employees" })
    ).toBeVisible();

    await expect(
        page.getByRole("heading", { name: "Add Employee" })
    ).toBeVisible();
});

test("navigation opens the Holiday Accounts page", async ({ page }) => {
    await login(page);

    await page.getByRole("link", { name: "Holiday Accounts" }).click();

    await expect(
        page.getByRole("heading", { name: "Holiday Accounts" })
    ).toBeVisible();

    await expect(
        page.getByRole("heading", { name: "Create Holiday Account" })
    ).toBeVisible();
});

test("navigation opens the Holiday Requests page", async ({ page }) => {
    await login(page);

    await page.getByRole("link", { name: "Holiday Requests" }).click();

    await expect(
        page.getByRole("heading", { name: "Holiday Requests" })
    ).toBeVisible();

    await expect(
        page.getByRole("heading", { name: "Submit Holiday Request" })
    ).toBeVisible();

    await expect(
        page.getByRole("heading", { name: "Review Settings" })
    ).toBeVisible();
});

test("Accounting can apply an effective-dated holiday rule preset", async ({
    page
}) => {
    await login(page);
    await page.goto("/administration");

    const presetSection = page.locator("section.employee-form").filter({
        has: page.getByRole("heading", { name: "Holiday rule preset" })
    });
    const tomorrow = new Date();
    tomorrow.setUTCDate(tomorrow.getUTCDate() + 1);

    await presetSection.getByLabel("Preset").selectOption(
        "Ferieloven (minimum)"
    );
    await presetSection.getByLabel("Effective from").fill(
        tomorrow.toISOString().slice(0, 10)
    );
    await presetSection.getByRole("button", { name: "Apply preset" }).click();

    await expect(
        page.getByText("The rule preset was applied successfully.")
    ).toBeVisible();
});

test("employee can be registered successfully", async ({ page }) => {
    await login(page);

    await page.goto("/employees");

    const uniqueEmail = `playwright-${Date.now()}@example.com`;

    await page.getByLabel("First Name").fill("Playwright");
    await page.getByLabel("Last Name").fill("Test");
    await page.getByLabel("Email").fill(uniqueEmail);
    await page.getByLabel("Username").fill(`playwright-${Date.now()}`);
    await page.getByLabel("Initial Password (at least 12 characters)")
        .fill("PlaywrightEmployeePassword2026!");
    await page.getByLabel("Employment Start Date").fill("2026-01-01");

    await page.getByRole("button", { name: "Add Employee" }).click();

    await expect(
        page.getByText("Employee and login created successfully.")
    ).toBeVisible();

    const employeeRow = page.getByRole("row").filter({
        hasText: uniqueEmail
    });

    await expect(
        employeeRow.getByRole("cell", { name: "Playwright Test" })
    ).toBeVisible();

    await expect(
        employeeRow.getByRole("cell", { name: uniqueEmail })
    ).toBeVisible();
});

test("employee can submit a holiday request successfully", async ({
                                                                      page,
                                                                      request
                                                                  }) => {
    await login(page);

    await page.goto("/holiday-requests");

    const session = await getAuthSession(page);

    const headers = {
        Authorization: `Bearer ${session.token}`
    };

    // The request must belong to the authenticated employee.
    const employeesResponse = await request.get(
        `${API_URL}/api/Employees`,
        { headers }
    );

    expect(employeesResponse.ok()).toBeTruthy();

    const employees = await employeesResponse.json() as Array<{
        employeeId: string;
        firstName: string;
        lastName: string;
    }>;

    const accountingEmployee = employees.find(
        employee => employee.employeeId === session.employeeId
    );

    expect(
        accountingEmployee,
        "The authenticated Accounting employee should exist"
    ).toBeDefined();

    // Confirm that the Accounting employee has a Weeks 1–5 account.
    const accountsResponse = await request.get(
        `${API_URL}/api/HolidayAccounts/employee/${session.employeeId}`,
        { headers }
    );

    expect(accountsResponse.ok()).toBeTruthy();

    const accounts = await accountsResponse.json() as Array<{
        accountType: number;
    }>;

    expect(
        accounts.some(account => account.accountType === 0),
        "The Accounting employee should have a Weeks 1–5 account"
    ).toBeTruthy();

    // Find an unused weekday for the authenticated employee.
    const requestsResponse = await request.get(
        `${API_URL}/api/HolidayRequests`,
        { headers }
    );

    expect(requestsResponse.ok()).toBeTruthy();

    const existingRequests = await requestsResponse.json() as Array<{
        employeeId: string;
        startDate: string;
        endDate: string;
        status: number;
    }>;

    const activeRequests = existingRequests.filter(
        holidayRequest =>
            holidayRequest.employeeId === session.employeeId &&
            (holidayRequest.status === 0 || holidayRequest.status === 1)
    );

    const date = new Date(Date.UTC(2027, 8, 1));
    let requestDate = "";

    for (let attempt = 0; attempt < 150; attempt++) {
        const dayOfWeek = date.getUTCDay();
        const candidate = date.toISOString().slice(0, 10);

        if (
            dayOfWeek !== 0 &&
            dayOfWeek !== 6 &&
            !activeRequests.some(
                holidayRequest =>
                    candidate >= holidayRequest.startDate &&
                    candidate <= holidayRequest.endDate
            )
        ) {
            requestDate = candidate;
            break;
        }

        date.setUTCDate(date.getUTCDate() + 1);
    }

    expect(
        requestDate,
        "An unused weekday should be available"
    ).not.toBe("");

    const submissionForm = page.locator("form").first();

    await submissionForm.getByLabel("Employee").selectOption(
        session.employeeId
    );

    await submissionForm.getByLabel("Holiday Account").selectOption("0");

    await submissionForm.getByLabel("Start Date").fill(requestDate);
    await submissionForm.getByLabel("End Date").fill(requestDate);

    const responsePromise = page.waitForResponse(response =>
        response.url().toLowerCase().includes("/api/holidayrequests") &&
        response.request().method() === "POST"
    );

    await submissionForm.getByRole("button", {
        name: "Submit Holiday Request"
    }).click();

    const apiResponse = await responsePromise;
    const responseBody = await apiResponse.text();

    expect(
        apiResponse.status(),
        `Holiday request API response: ${apiResponse.status()}\n${responseBody}`
    ).toBe(201);

    await expect(
        page.getByText("Holiday request submitted successfully.")
    ).toBeVisible();

    const requestRow = page.getByRole("row").filter({
        hasText: `${accountingEmployee!.firstName} ${accountingEmployee!.lastName}`
    }).filter({
        hasText: requestDate
    });

    await expect(
        requestRow.getByRole("cell", { name: "Pending" })
    ).toBeVisible();
});
