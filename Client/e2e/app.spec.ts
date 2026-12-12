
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

test("employee can submit a holiday request successfully", async ({ page }) => {
    await page.goto("/holiday-requests");

    const dayOffset = Math.floor(Date.now() / 1000) % 150;

    const requestDate = new Date(
        Date.UTC(2027, 6, 1 + dayOffset)
    ).toISOString().slice(0, 10);

    const submissionForm = page.locator("form");

    await submissionForm.getByLabel("Employee").selectOption({
        label: "Jane Doe"
    });

    await submissionForm.getByLabel("Holiday Account").selectOption("0");

    await submissionForm.getByLabel("Start Date").fill(requestDate);
    await submissionForm.getByLabel("End Date").fill(requestDate);

    await submissionForm.getByRole("button", {
        name: "Submit Holiday Request"
    }).click();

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
