
import { test, expect } from "@playwright/test";

test("dashboard loads successfully", async ({ page }) => {
    await page.goto("/");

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

test("navigation opens the Employees page", async ({ page }) => {
    await page.goto("/");

    await page.getByRole("link", { name: "Employees" }).click();

    await expect(
        page.getByRole("heading", { name: "Employees" })
    ).toBeVisible();

    await expect(
        page.getByRole("heading", { name: "Add Employee" })
    ).toBeVisible();
});

test("navigation opens the Holiday Accounts page", async ({ page }) => {
    await page.goto("/");

    await page.getByRole("link", { name: "Holiday Accounts" }).click();

    await expect(
        page.getByRole("heading", { name: "Holiday Accounts" })
    ).toBeVisible();

    await expect(
        page.getByRole("heading", { name: "Create Holiday Account" })
    ).toBeVisible();
});

test("navigation opens the Holiday Requests page", async ({ page }) => {
    await page.goto("/");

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

test("employee can be registered successfully", async ({ page }) => {
    await page.goto("/employees");

    const uniqueEmail = `playwright-${Date.now()}@example.com`;

    await page.getByLabel("First Name").fill("Playwright");
    await page.getByLabel("Last Name").fill("Test");
    await page.getByLabel("Email").fill(uniqueEmail);
    await page.getByLabel("Employment Start Date").fill("2026-01-01");

    await page.getByRole("button", { name: "Add Employee" }).click();

    await expect(
        page.getByText("Employee created successfully.")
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
    await page.goto("/holiday-requests");

    // Find the seeded Jane Doe employee by her unique email.
    const employeesResponse = await request.get(
        "http://localhost:5091/api/Employees"
    );

    expect(employeesResponse.ok()).toBeTruthy();

    const employees = await employeesResponse.json() as Array<{
        employeeId: string;
        firstName: string;
        lastName: string;
        email: string;
    }>;

    const jane = employees.find(
        employee => employee.email === "jane.doe@example.com"
    );

    expect(jane, "The seeded Jane Doe employee should exist").toBeDefined();

    // Confirm that this exact employee has a Weeks 1–5 account.
    const accountsResponse = await request.get(
        `http://localhost:5091/api/HolidayAccounts/employee/${jane!.employeeId}`
    );

    expect(accountsResponse.ok()).toBeTruthy();

    const accounts = await accountsResponse.json() as Array<{
        accountType: number;
    }>;

    expect(
        accounts.some(account => account.accountType === 0),
        "Jane Doe should have a Weeks 1–5 account"
    ).toBeTruthy();

    // Find an unused weekday for this employee.
    const requestsResponse = await request.get(
        "http://localhost:5091/api/HolidayRequests"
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
            holidayRequest.employeeId === jane!.employeeId &&
            (holidayRequest.status === 0 || holidayRequest.status === 1)
    );

    const date = new Date(Date.UTC(2027, 6, 1));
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

    expect(requestDate, "An unused weekday should be available").not.toBe("");

    const submissionForm = page.locator("form").first();

    // Select the exact employee ID, not just the employee's name.
    await submissionForm.getByLabel("Employee").selectOption(
        jane!.employeeId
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
        hasText: "Jane Doe"
    }).filter({
        hasText: requestDate
    });

    await expect(
        requestRow.getByRole("cell", { name: "Pending" })
    ).toBeVisible();
});
