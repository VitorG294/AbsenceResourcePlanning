/* eslint-disable react-hooks/exhaustive-deps */
import { useEffect, useState, type FormEvent } from "react";
import { BrowserRouter, Routes, Route, NavLink } from "react-router";
import {
    Api,
    type EmployeeResponse,
    type HolidayAccount,
    type HolidayAccountType,
    type HolidayRequestResponse
} from "./api/Api";
import "./App.css";

interface LoginResponse {
    token: string;
    userAccountId: string;
    employeeId: string;
    username: string;
    role: string;
    expiresAt: string;
}

type AuthSession = LoginResponse;

const SESSION_STORAGE_KEY = "absence-resource-planning-session";

const api = new Api<string>({
    baseUrl: import.meta.env.VITE_API_URL ||
        (import.meta.env.DEV ? "http://localhost:5091" : window.location.origin),
    baseApiParams: {
        secure: true
    },
    securityWorker: (token) =>
        token
            ? {
                headers: {
                    Authorization: `Bearer ${token}`
                }
            }
            : {}
});

function loadStoredSession(): AuthSession | null {
    const storedSession = localStorage.getItem(SESSION_STORAGE_KEY);

    if (!storedSession) {
        api.setSecurityData(null);
        return null;
    }

    try {
        const savedSession = JSON.parse(storedSession) as AuthSession;

        if (
            savedSession.token &&
            savedSession.expiresAt &&
            new Date(savedSession.expiresAt).getTime() > Date.now()
        ) {
            api.setSecurityData(savedSession.token);
            return savedSession;
        }
    } catch {
        // Invalid stored session.
    }

    localStorage.removeItem(SESSION_STORAGE_KEY);
    api.setSecurityData(null);

    return null;
}

function Login({ onLogin }: { onLogin: (session: AuthSession) => void }) {
    const [username, setUsername] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");
    const [loading, setLoading] = useState(false);
    const [canBootstrap, setCanBootstrap] = useState(false);
    const [bootstrapMode, setBootstrapMode] = useState(false);
    const [bootstrapStatusError, setBootstrapStatusError] = useState("");
    const [bootstrapError, setBootstrapError] = useState("");
    const [bootstrapSuccess, setBootstrapSuccess] = useState("");
    const [bootstrapLoading, setBootstrapLoading] = useState(false);
    const [bootstrapToken, setBootstrapToken] = useState("");
    const [firstName, setFirstName] = useState("");
    const [lastName, setLastName] = useState("");
    const [email, setEmail] = useState("");
    const [employmentStartDate, setEmploymentStartDate] = useState("");
    const [bootstrapUsername, setBootstrapUsername] = useState("");
    const [bootstrapPassword, setBootstrapPassword] = useState("");

    useEffect(() => {
        let cancelled = false;

        async function checkBootstrapStatus() {
            try {
                const response = await fetch(
                    `${api.baseUrl}/api/auth/bootstrap-status`,
                    { cache: "no-store" }
                );

                if (!response.ok) {
                    throw new Error(
                        `Bootstrap status returned ${response.status}.`
                    );
                }

                const status = await response.json() as {
                    canBootstrap?: unknown;
                };

                if (typeof status.canBootstrap !== "boolean") {
                    throw new Error("Bootstrap status response is invalid.");
                }

                if (!cancelled) {
                    setCanBootstrap(status.canBootstrap);
                }
            } catch (error) {
                console.error(error);

                if (!cancelled) {
                    setBootstrapStatusError(
                        "Could not check first-time setup availability."
                    );
                }
            }
        }

        void checkBootstrapStatus();

        return () => {
            cancelled = true;
        };
    }, []);

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");
        setLoading(true);

        try {
            const response = await fetch(`${api.baseUrl}/api/auth/login`, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({ username, password })
            });

            if (!response.ok) {
                setError("Invalid username or password.");
                return;
            }

            const loginResponse = await response.json() as LoginResponse;

            if (!loginResponse.token || !loginResponse.expiresAt) {
                setError("The server returned an invalid login response.");
                return;
            }

            onLogin(loginResponse);
        } catch (error) {
            console.error(error);
            setError("Could not connect to the server. Check that the API is running.");
        } finally {
            setLoading(false);
        }
    }

    async function handleBootstrapSubmit(
        event: FormEvent<HTMLFormElement>
    ) {
        event.preventDefault();
        setBootstrapError("");
        setBootstrapSuccess("");
        setBootstrapLoading(true);

        try {
            const response = await fetch(
                `${api.baseUrl}/api/auth/bootstrap-accounting`,
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        "X-Bootstrap-Token": bootstrapToken
                    },
                    body: JSON.stringify({
                        firstName,
                        lastName,
                        email,
                        employmentStartDate,
                        isHourlyPaid: false,
                        username: bootstrapUsername,
                        password: bootstrapPassword
                    })
                }
            );

            if (response.status === 404) {
                setBootstrapError(
                    "Setup is unavailable or the bootstrap token is invalid."
                );
                return;
            }

            if (response.status === 409) {
                setCanBootstrap(false);
                setBootstrapMode(false);
                setBootstrapError(
                    "An account already exists. Sign in instead."
                );
                return;
            }

            if (response.status === 400) {
                setBootstrapError(
                    "Check the account details and use a password of at least 12 characters."
                );
                return;
            }

            if (!response.ok) {
                setBootstrapError(
                    "Could not create the initial Accounting account."
                );
                return;
            }

            setCanBootstrap(false);
            setBootstrapMode(false);
            setUsername(bootstrapUsername);
            setBootstrapPassword("");
            setBootstrapSuccess(
                "Account created. Remove Bootstrap__Token from Railway Variables, then sign in."
            );
        } catch (error) {
            console.error(error);
            setBootstrapError(
                "Could not connect to the server. Check that the API is running."
            );
        } finally {
            setBootstrapToken("");
            setBootstrapLoading(false);
        }
    }

    return (
        <main className="content">
            <section className="employee-form">
                <h1>Absence Resource Planning</h1>

                {bootstrapMode ? (
                    <>
                        <h2>First-time Accounting setup</h2>
                        <p>
                            Create the first Accounting account. This setup
                            closes after the account is created.
                        </p>

                        <form onSubmit={handleBootstrapSubmit}>
                            <div className="form-grid">
                                <label>
                                    First Name
                                    <input
                                        type="text"
                                        value={firstName}
                                        onChange={(event) =>
                                            setFirstName(event.target.value)}
                                        autoComplete="given-name"
                                        required
                                    />
                                </label>

                                <label>
                                    Last Name
                                    <input
                                        type="text"
                                        value={lastName}
                                        onChange={(event) =>
                                            setLastName(event.target.value)}
                                        autoComplete="family-name"
                                        required
                                    />
                                </label>

                                <label>
                                    Email
                                    <input
                                        type="email"
                                        value={email}
                                        onChange={(event) =>
                                            setEmail(event.target.value)}
                                        autoComplete="email"
                                        required
                                    />
                                </label>

                                <label>
                                    Employment Start Date
                                    <input
                                        type="date"
                                        value={employmentStartDate}
                                        onChange={(event) =>
                                            setEmploymentStartDate(
                                                event.target.value)}
                                        required
                                    />
                                </label>

                                <label>
                                    Username
                                    <input
                                        type="text"
                                        value={bootstrapUsername}
                                        onChange={(event) =>
                                            setBootstrapUsername(
                                                event.target.value)}
                                        autoComplete="username"
                                        required
                                    />
                                </label>

                                <label>
                                    Password
                                    <input
                                        type="password"
                                        value={bootstrapPassword}
                                        onChange={(event) =>
                                            setBootstrapPassword(
                                                event.target.value)}
                                        autoComplete="new-password"
                                        minLength={12}
                                        required
                                    />
                                </label>

                                <label>
                                    Bootstrap Token
                                    <input
                                        type="password"
                                        value={bootstrapToken}
                                        onChange={(event) =>
                                            setBootstrapToken(
                                                event.target.value)}
                                        autoComplete="off"
                                        required
                                    />
                                </label>
                            </div>

                            <button
                                type="submit"
                                disabled={bootstrapLoading}
                            >
                                {bootstrapLoading
                                    ? "Creating account..."
                                    : "Create Accounting Account"}
                            </button>
                            <button
                                type="button"
                                onClick={() => setBootstrapMode(false)}
                            >
                                Back to login
                            </button>
                        </form>

                        {bootstrapError && (
                            <p className="error-message">{bootstrapError}</p>
                        )}
                    </>
                ) : (
                    <>
                        <h2>Login</h2>
                        <p>Sign in with your employee account to continue.</p>

                        <form onSubmit={handleSubmit}>
                            <div className="form-grid">
                                <label>
                                    Username
                                    <input
                                        type="text"
                                        value={username}
                                        onChange={(event) =>
                                            setUsername(event.target.value)}
                                        autoComplete="username"
                                        required
                                    />
                                </label>

                                <label>
                                    Password
                                    <input
                                        type="password"
                                        value={password}
                                        onChange={(event) =>
                                            setPassword(event.target.value)}
                                        autoComplete="current-password"
                                        required
                                    />
                                </label>
                            </div>

                            <button type="submit" disabled={loading}>
                                {loading ? "Logging in..." : "Login"}
                            </button>
                            {canBootstrap && (
                                <button
                                    type="button"
                                    onClick={() => {
                                        setError("");
                                        setBootstrapError("");
                                        setBootstrapMode(true);
                                    }}
                                >
                                    First-time setup
                                </button>
                            )}
                        </form>

                        {error && <p className="error-message">{error}</p>}
                        {bootstrapStatusError && (
                            <p className="error-message">
                                {bootstrapStatusError}
                            </p>
                        )}
                        {bootstrapSuccess && (
                            <p className="success-message">
                                {bootstrapSuccess}
                            </p>
                        )}
                    </>
                )}
            </section>
        </main>
    );
}

function Dashboard({ session }: { session: AuthSession }) {
    const [liability, setLiability] = useState<{
        totalLiabilityDkk?: number;
        employees?: unknown[];
    } | null>(null);

    useEffect(() => {
        if (session.role !== "Accounting") {
            return;
        }

        void api.request<{ totalLiabilityDkk?: number; employees?: unknown[] }, unknown>({
            secure: true,
            path: "/api/holiday-administration/liability/company",
            format: "json"
        }).then((response) => setLiability(response.data))
          .catch(() => setLiability(null));
    }, [session.role]);

    return (
        <div>
            <h1>Dashboard</h1>
            <p>Welcome to the Absence Resource Planning System.</p>
            {session.role === "Accounting" && (
                <section className="employee-list">
                    <h2>Company holiday liability</h2>
                    {liability
                        ? `${Number(liability.totalLiabilityDkk ?? 0).toLocaleString("da-DK")} DKK`
                        : "Liability is calculated from salary history and remaining balances."}
                </section>
            )}
        </div>
    );
}

function Administration() {
    const [employees, setEmployees] = useState<EmployeeResponse[]>([]);
    const [employeeAccounts, setEmployeeAccounts] = useState<HolidayAccount[]>([]);
    const [payouts, setPayouts] = useState<Array<Record<string, unknown>>>([]);
    const [rulePresets, setRulePresets] = useState<Array<{
        name: string;
        description: string;
        isActive: boolean;
    }>>([]);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    const [employeeId, setEmployeeId] = useState("");
    const [month, setMonth] = useState(
        new Date().toISOString().slice(0, 7)
    );
    const [salaryFrom, setSalaryFrom] = useState("");
    const [monthlySalary, setMonthlySalary] = useState("");
    const [qualifyingSalary, setQualifyingSalary] = useState("");
    const [ruleKey, setRuleKey] = useState("week_6_enabled");
    const [ruleValue, setRuleValue] = useState("1");
    const [ruleFrom, setRuleFrom] = useState("");
    const [presetName, setPresetName] = useState("");
    const [presetFrom, setPresetFrom] = useState(
        new Date().toISOString().slice(0, 10)
    );
    const [weekday, setWeekday] = useState("1");
    const [workingHours, setWorkingHours] = useState("7.5");
    const [scheduleFrom, setScheduleFrom] = useState("");
    const [nonWorkingDate, setNonWorkingDate] = useState("");
    const [nonWorkingName, setNonWorkingName] = useState("");
    const [nonWorkingType, setNonWorkingType] = useState("0");
    const [transferAccount, setTransferAccount] = useState("0");
    const [transferAmount, setTransferAmount] = useState("");
    const [transferDate, setTransferDate] = useState("");
    const [transferFromPeriodEnd, setTransferFromPeriodEnd] = useState("");
    const [transferReference, setTransferReference] = useState("");
    const [payoutAccount, setPayoutAccount] = useState("0");
    const [payoutAccountId, setPayoutAccountId] = useState("");
    const [payoutTrigger, setPayoutTrigger] = useState("0");
    const [payoutDate, setPayoutDate] = useState("");
    const [obstacleType, setObstacleType] = useState("0");
    const [obstacleStart, setObstacleStart] = useState("");
    const [obstacleEnd, setObstacleEnd] = useState("");
    const [obstacleReason, setObstacleReason] = useState("");
    const [documentationRequired, setDocumentationRequired] =
        useState(true);
    const [documentationProvided, setDocumentationProvided] =
        useState(false);

    useEffect(() => {
        void Promise.all([
            api.api.employeesList(),
            api.request<Array<Record<string, unknown>>, unknown>({
                secure: true,
                path: "/api/holiday-payouts",
                format: "json"
            }),
            api.request<typeof rulePresets, unknown>({
                secure: true,
                path: "/api/rules/presets",
                format: "json"
            })
        ]).then(([employeeResponse, payoutResponse, presetResponse]) => {
            setEmployees(employeeResponse.data);
            setPayouts(payoutResponse.data);
            setRulePresets(presetResponse.data);
            setPresetName(
                presetResponse.data.find((preset) => preset.isActive)?.name ??
                presetResponse.data[0]?.name ??
                ""
            );
        }).catch(() => setError("Could not load administration data."));
    }, []);

    useEffect(() => {
        if (!employeeId) {
            return;
        }

        let cancelled = false;
        void api.api.holidayAccountsEmployeeDetail(employeeId)
            .then((response) => {
                if (cancelled) {
                    return;
                }
                setEmployeeAccounts(response.data);
                setPayoutAccountId("");
            })
            .catch((requestError) => {
                if (cancelled) {
                    return;
                }
                console.error(requestError);
                setError("Could not load the employee's holiday accounts.");
            });

        return () => {
            cancelled = true;
        };
    }, [employeeId]);

    async function run(path: string, body?: unknown) {
        setError("");
        setMessage("");
        try {
            await api.request({
                secure: true,
                path,
                method: body ? "POST" : "GET",
                body,
                format: "json"
            });
            setMessage("The operation completed successfully.");
        } catch (requestError) {
            console.error(requestError);
            setError("The operation could not be completed.");
        }
    }

    async function runAccrual(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run(
            `/api/holiday-administration/accrual/${employeeId}?month=${month}-01`
        );
    }

    async function runLiability() {
        await run(`/api/holiday-administration/liability/${employeeId}`);
    }

    async function settleEmployee() {
        await run(`/api/holiday-payouts/settle/${employeeId}`);
    }

    async function saveSalary(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run("/api/salary", {
            employeeId,
            effectiveFrom: salaryFrom,
            monthlySalary: Number(monthlySalary),
            holidayQualifyingSalary: Number(qualifyingSalary)
        });
    }

    async function saveRule(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run("/api/rules", {
            key: ruleKey,
            decimalValue: Number(ruleValue),
            effectiveFrom: ruleFrom
        });
    }

    async function applyRulePreset(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");
        setMessage("");
        try {
            await api.request({
                secure: true,
                path: `/api/rules/presets/${encodeURIComponent(presetName)}/apply?effectiveFrom=${presetFrom}`,
                method: "POST",
                body: {},
                format: "json"
            });
            setMessage("The rule preset was applied successfully.");
        } catch (requestError) {
            console.error(requestError);
            setError("The rule preset could not be applied.");
        }
    }

    async function saveSchedule(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run("/api/work-schedules", {
            employeeId,
            dayOfWeek: Number(weekday),
            workingHours: Number(workingHours),
            effectiveFrom: scheduleFrom
        });
    }

    async function saveNonWorkingDay(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run("/api/non-working-days", {
            date: nonWorkingDate,
            name: nonWorkingName,
            type: Number(nonWorkingType)
        });
    }

    async function saveTransfer(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run("/api/holiday-transfers", {
            employeeId,
            accountType: Number(transferAccount),
            agreementDate: transferDate,
            fromPeriodEnd: transferFromPeriodEnd,
            transferredAmount: Number(transferAmount),
            documentReference: transferReference
        });
    }

    async function savePayout(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run("/api/holiday-payouts", {
            employeeId,
            holidayAccountId: payoutAccountId,
            accountType: Number(payoutAccount),
            trigger: Number(payoutTrigger),
            triggerDate: payoutDate
        });
    }

    async function saveObstacle(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        await run("/api/holiday-obstacles", {
            employeeId,
            type: Number(obstacleType),
            startDate: obstacleStart,
            endDate: obstacleEnd || null,
            reason: obstacleReason,
            documentationRequired,
            documentationProvided
        });
    }

    return (
        <div>
            <h1>Holiday Administration</h1>
            <p>Manage rules, accrual, salaries, calendars, transfers, payouts and obstacles.</p>

            {error && <p className="error-message">{error}</p>}
            {message && <p className="success-message">{message}</p>}

            <section className="employee-form">
                <h2>Employee and processing</h2>
                <div className="form-grid">
                    <label>
                        Employee
                        <select value={employeeId} onChange={(event) => setEmployeeId(event.target.value)} required>
                            <option value="">Select an employee</option>
                            {employees.map((employee) => (
                                <option key={employee.employeeId} value={employee.employeeId}>
                                    {employee.firstName} {employee.lastName}
                                </option>
                            ))}
                        </select>
                    </label>
                    <label>
                        Month
                        <input type="month" value={month} onChange={(event) => setMonth(event.target.value)} />
                    </label>
                </div>
                <div className="request-actions">
                    <form onSubmit={runAccrual}>
                        <button type="submit" disabled={!employeeId}>Run monthly accrual</button>
                    </form>
                    <button type="button" disabled={!employeeId} onClick={runLiability}>Calculate liability</button>
                    <button type="button" disabled={!employeeId} onClick={settleEmployee}>Create termination settlement</button>
                </div>
            </section>

            <section className="employee-form">
                <h2>Salary history</h2>
                <form onSubmit={saveSalary}>
                    <div className="form-grid">
                        <label>Effective from<input type="date" value={salaryFrom} onChange={(event) => setSalaryFrom(event.target.value)} required /></label>
                        <label>Monthly salary<input type="number" min="0" step="0.01" value={monthlySalary} onChange={(event) => setMonthlySalary(event.target.value)} required /></label>
                        <label>Holiday-qualifying salary<input type="number" min="0" step="0.01" value={qualifyingSalary} onChange={(event) => setQualifyingSalary(event.target.value)} required /></label>
                    </div>
                    <button type="submit" disabled={!employeeId}>Save salary</button>
                </form>
            </section>

            <section className="employee-form">
                <h2>Holiday rule preset</h2>
                <form onSubmit={applyRulePreset}>
                    <div className="form-grid">
                        <label>
                            Preset
                            <select
                                value={presetName}
                                onChange={(event) => setPresetName(event.target.value)}
                                required
                            >
                                {rulePresets.map((preset) => (
                                    <option key={preset.name} value={preset.name}>
                                        {preset.name}
                                    </option>
                                ))}
                            </select>
                        </label>
                        <label>
                            Effective from
                            <input
                                type="date"
                                value={presetFrom}
                                onChange={(event) => setPresetFrom(event.target.value)}
                                required
                            />
                        </label>
                    </div>
                    <button type="submit" disabled={!presetName}>
                        Apply preset
                    </button>
                </form>
            </section>

            <section className="employee-form">
                <h2>Effective-dated rule</h2>
                <form onSubmit={saveRule}>
                    <div className="form-grid">
                        <label>Rule key<input value={ruleKey} onChange={(event) => setRuleKey(event.target.value)} required /></label>
                        <label>Decimal value<input type="number" step="0.000001" value={ruleValue} onChange={(event) => setRuleValue(event.target.value)} required /></label>
                        <label>Effective from<input type="date" value={ruleFrom} onChange={(event) => setRuleFrom(event.target.value)} required /></label>
                    </div>
                    <button type="submit">Save rule</button>
                </form>
            </section>

            <section className="employee-form">
                <h2>Work schedule</h2>
                <form onSubmit={saveSchedule}>
                    <div className="form-grid">
                        <label>Weekday<select value={weekday} onChange={(event) => setWeekday(event.target.value)}><option value="1">Monday</option><option value="2">Tuesday</option><option value="3">Wednesday</option><option value="4">Thursday</option><option value="5">Friday</option><option value="6">Saturday</option><option value="0">Sunday</option></select></label>
                        <label>Working hours<input type="number" min="0" max="24" step="0.25" value={workingHours} onChange={(event) => setWorkingHours(event.target.value)} required /></label>
                        <label>Effective from<input type="date" value={scheduleFrom} onChange={(event) => setScheduleFrom(event.target.value)} required /></label>
                    </div>
                    <button type="submit" disabled={!employeeId}>Save schedule</button>
                </form>
            </section>

            <section className="employee-form">
                <h2>Non-working day</h2>
                <form onSubmit={saveNonWorkingDay}>
                    <div className="form-grid">
                        <label>Date<input type="date" value={nonWorkingDate} onChange={(event) => setNonWorkingDate(event.target.value)} required /></label>
                        <label>Name<input value={nonWorkingName} onChange={(event) => setNonWorkingName(event.target.value)} required /></label>
                        <label>Type<select value={nonWorkingType} onChange={(event) => setNonWorkingType(event.target.value)}><option value="0">Public holiday</option><option value="1">Company day off</option></select></label>
                    </div>
                    <button type="submit">Save calendar day</button>
                </form>
            </section>

            <section className="employee-form">
                <h2>Written transfer agreement</h2>
                <form onSubmit={saveTransfer}>
                    <div className="form-grid">
                        <label>Account<select value={transferAccount} onChange={(event) => setTransferAccount(event.target.value)}><option value="0">Weeks 1–5</option><option value="1">Week 6</option></select></label>
                        <label>Agreement date<input type="date" value={transferDate} onChange={(event) => setTransferDate(event.target.value)} required /></label>
                        <label>Earning period end<input type="date" value={transferFromPeriodEnd} onChange={(event) => setTransferFromPeriodEnd(event.target.value)} required /></label>
                        <label>Amount in account units<input type="number" min="0" step="0.25" value={transferAmount} onChange={(event) => setTransferAmount(event.target.value)} required /></label>
                        <label>Document reference<input value={transferReference} onChange={(event) => setTransferReference(event.target.value)} /></label>
                    </div>
                    <button type="submit" disabled={!employeeId}>Record transfer</button>
                </form>
            </section>

            <section className="employee-form">
                <h2>Payout trigger</h2>
                <form onSubmit={savePayout}>
                    <div className="form-grid">
                        <label>Account period<select value={payoutAccountId} onChange={(event) => {
                            const selectedAccount = employeeAccounts.find((account) => account.holidayAccountId === event.target.value);
                            setPayoutAccountId(event.target.value);
                            if (selectedAccount) {
                                setPayoutAccount(String(selectedAccount.accountType ?? 0));
                            }
                        }} required>
                            <option value="">Select an account period</option>
                            {employeeAccounts
                                .filter((account) => account.employeeId === employeeId)
                                .map((account) => (
                                <option key={account.holidayAccountId} value={account.holidayAccountId}>
                                    {account.accountType === 0 ? "Weeks 1–5" : "Week 6"} ({account.earningPeriodStart} – {account.earningPeriodEnd})
                                </option>
                                ))}
                        </select></label>
                        <label>Trigger<select value={payoutTrigger} onChange={(event) => setPayoutTrigger(event.target.value)}><option value="0">Resignation</option><option value="1">Dismissal</option><option value="2">Fifth-week deadline</option><option value="3">Week-6 deadline</option><option value="4">Holiday obstacle</option><option value="5">Retirement</option><option value="6">Leaving labour market</option><option value="7">Death</option></select></label>
                        <label>Trigger date<input type="date" value={payoutDate} onChange={(event) => setPayoutDate(event.target.value)} required /></label>
                    </div>
                    <button type="submit" disabled={!employeeId || !payoutAccountId}>Create payout</button>
                </form>
            </section>

            <section className="employee-form">
                <h2>Holiday obstacle</h2>
                <form onSubmit={saveObstacle}>
                    <div className="form-grid">
                        <label>Type<select value={obstacleType} onChange={(event) => setObstacleType(event.target.value)}><option value="0">Illness</option><option value="1">Parental leave</option><option value="2">Strike</option><option value="3">Employer cancellation</option><option value="4">Force majeure</option><option value="5">Other</option></select></label>
                        <label>Start<input type="date" value={obstacleStart} onChange={(event) => setObstacleStart(event.target.value)} required /></label>
                        <label>End<input type="date" value={obstacleEnd} onChange={(event) => setObstacleEnd(event.target.value)} /></label>
                        <label>Reason<input value={obstacleReason} onChange={(event) => setObstacleReason(event.target.value)} required /></label>
                        <label className="checkbox-label"><input type="checkbox" checked={documentationRequired} onChange={(event) => setDocumentationRequired(event.target.checked)} />Documentation required</label>
                        <label className="checkbox-label"><input type="checkbox" checked={documentationProvided} onChange={(event) => setDocumentationProvided(event.target.checked)} />Documentation provided</label>
                    </div>
                    <button type="submit" disabled={!employeeId}>Record obstacle</button>
                </form>
            </section>

            <section className="employee-list">
                <h2>Payout overview</h2>
                {payouts.length === 0 ? <p>No payouts created.</p> : (
                    <table>
                        <thead><tr><th>Employee</th><th>Account</th><th>Trigger</th><th>Amount</th><th>Status</th></tr></thead>
                        <tbody>{payouts.map((payout) => (
                            <tr key={String(payout.holidayPayoutId)}>
                                <td>{String(payout.employeeId ?? "")}</td>
                                <td>{payout.accountType === 0 ? "Weeks 1–5" : "Week 6"}</td>
                                <td>{String(payout.trigger)}</td>
                                <td>{String(payout.amountDkk)} DKK</td>
                                <td>{String(payout.status)}</td>
                            </tr>
                        ))}</tbody>
                    </table>
                )}
            </section>
        </div>
    );
}

function Employees() {
    const [employees, setEmployees] = useState<EmployeeResponse[]>([]);
    const [firstName, setFirstName] = useState("");
    const [lastName, setLastName] = useState("");
    const [email, setEmail] = useState("");
    const [username, setUsername] = useState("");
    const [password, setPassword] = useState("");
    const [employmentStartDate, setEmploymentStartDate] = useState("");
    const [employmentEndDate, setEmploymentEndDate] = useState("");
    const [isHourlyPaid, setIsHourlyPaid] = useState(false);
    const [employmentEndReason, setEmploymentEndReason] = useState("");

    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");

    async function loadEmployees() {
        try {
            const response = await api.api.employeesList();
            setError("");
            setEmployees(response.data);
        } catch (error) {
            console.error(error);
            setError("Could not load employees. Check that the API is running.");
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void Promise.resolve().then(() => loadEmployees());
    }, []);

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");
        setSuccess("");

        try {
            await api.api.employeesCreate({
                firstName,
                lastName,
                email,
                username,
                password,
                employmentStartDate,
                employmentEndDate: employmentEndDate || null,
                isHourlyPaid,
                employmentEndReason: employmentEndReason
                    ? Number(employmentEndReason)
                    : null
            });

            setFirstName("");
            setLastName("");
            setEmail("");
            setUsername("");
            setPassword("");
            setEmploymentStartDate("");
            setEmploymentEndDate("");
            setIsHourlyPaid(false);
            setEmploymentEndReason("");

            setSuccess("Employee and login created successfully.");
            await loadEmployees();
        } catch (error) {
            console.error(error);
            setError("Could not create employee. Check the information and try again.");
        }
    }

    return (
        <div>
            <h1>Employees</h1>
            <p>View and register employees.</p>

            <section className="employee-form">
                <h2>Add Employee</h2>

                <form onSubmit={handleSubmit}>
                    <div className="form-grid">
                        <label>
                            First Name
                            <input
                                type="text"
                                value={firstName}
                                onChange={(event) => setFirstName(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Last Name
                            <input
                                type="text"
                                value={lastName}
                                onChange={(event) => setLastName(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Email
                            <input
                                type="email"
                                value={email}
                                onChange={(event) => setEmail(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Username
                            <input
                                type="text"
                                value={username}
                                onChange={(event) => setUsername(event.target.value)}
                                autoComplete="username"
                                required
                            />
                        </label>

                        <label>
                            Initial Password (at least 12 characters)
                            <input
                                type="password"
                                value={password}
                                onChange={(event) => setPassword(event.target.value)}
                                autoComplete="new-password"
                                minLength={12}
                                required
                            />
                        </label>

                        <label>
                            Employment Start Date
                            <input
                                type="date"
                                value={employmentStartDate}
                                onChange={(event) => setEmploymentStartDate(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Employment End Date (Optional)
                            <input
                                type="date"
                                value={employmentEndDate}
                                onChange={(event) => setEmploymentEndDate(event.target.value)}
                            />
                        </label>

                        <label>
                            Employment End Reason
                            <select
                                value={employmentEndReason}
                                onChange={(event) => setEmploymentEndReason(event.target.value)}
                            >
                                <option value="">Currently employed</option>
                                <option value="0">Resignation</option>
                                <option value="1">Dismissal</option>
                                <option value="2">Retirement</option>
                                <option value="3">Leaving the labour market</option>
                                <option value="4">Death</option>
                            </select>
                        </label>

                        <label className="checkbox-label">
                            <input
                                type="checkbox"
                                checked={isHourlyPaid}
                                onChange={(event) => setIsHourlyPaid(event.target.checked)}
                            />
                            Hourly Paid
                        </label>
                    </div>

                    <button type="submit">Add Employee</button>
                </form>

                {error && <p className="error-message">{error}</p>}
                {success && <p className="success-message">{success}</p>}
            </section>

            <section className="employee-list">
                <h2>Employee List</h2>

                {loading ? (
                    <p>Loading employees...</p>
                ) : employees.length === 0 ? (
                    <p>No employees found.</p>
                ) : (
                    <table>
                        <thead>
                        <tr>
                            <th>Name</th>
                            <th>Email</th>
                            <th>Employment Start</th>
                            <th>Employment End</th>
                            <th>Hourly Paid</th>
                        </tr>
                        </thead>

                        <tbody>
                        {employees.map((employee) => (
                            <tr key={employee.employeeId}>
                                <td>{employee.firstName} {employee.lastName}</td>
                                <td>{employee.email}</td>
                                <td>{employee.employmentStartDate}</td>
                                <td>{employee.employmentEndDate || "Currently employed"}</td>
                                <td>{employee.isHourlyPaid ? "Yes" : "No"}</td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                )}
            </section>
        </div>
    );
}

function HolidayAccounts({ session }: { session: AuthSession }) {
    const [employees, setEmployees] = useState<EmployeeResponse[]>([]);
    const [accounts, setAccounts] = useState<HolidayAccount[]>([]);

    const [employeeId, setEmployeeId] = useState("");
    const [accountType, setAccountType] = useState("0");
    const [balance, setBalance] = useState("185");
    const [earningPeriodStart, setEarningPeriodStart] = useState("");
    const [earningPeriodEnd, setEarningPeriodEnd] = useState("");
    const [usagePeriodStart, setUsagePeriodStart] = useState("");
    const [usagePeriodEnd, setUsagePeriodEnd] = useState("");

    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");

    async function loadHolidayAccounts() {
        try {
            if (session.role !== "Accounting") {
                const accountResponse =
                    await api.api.holidayAccountsEmployeeDetail(session.employeeId);
                setEmployees([{
                    employeeId: session.employeeId,
                    firstName: session.username,
                    lastName: ""
                }]);
                setAccounts(accountResponse.data);
                setEmployeeId(session.employeeId);
                setLoading(false);
                return;
            }

            const employeeResponse = await api.api.employeesList();
            setError("");
            const employeeList = employeeResponse.data;

            setEmployees(employeeList);

            const accountResponses = await Promise.all(
                employeeList.map(async (employee) => {
                    if (!employee.employeeId) {
                        return [];
                    }

                    const response = await api.api.holidayAccountsEmployeeDetail(
                        employee.employeeId
                    );

                    return response.data;
                })
            );

            setAccounts(accountResponses.flat());
        } catch (error) {
            console.error(error);
            setError("Could not load holiday accounts. Check that the API is running.");
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void Promise.resolve().then(() => loadHolidayAccounts());
    }, []);

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");
        setSuccess("");

        try {
            await api.api.holidayAccountsCreate({
                employeeId,
                accountType: Number(accountType) as HolidayAccountType,
                balance: Number(balance),
                earningPeriodStart,
                earningPeriodEnd,
                usagePeriodStart,
                usagePeriodEnd
            });

            setSuccess("Holiday account created successfully.");
            setEmployeeId("");
            setAccountType("0");
            setBalance("185");
            setEarningPeriodStart("");
            setEarningPeriodEnd("");
            setUsagePeriodStart("");
            setUsagePeriodEnd("");

            await loadHolidayAccounts();
        } catch (error) {
            console.error(error);
            setError("Could not create holiday account. Check the information or whether this account already exists.");
        }
    }

    function getAccountTypeName(type?: number) {
        switch (type) {
            case 0:
                return "Weeks 1–5";
            case 1:
                return "Week 6";
            default:
                return "Unknown";
        }
    }

    function getEmployeeName(id?: string) {
        const employee = employees.find((item) => item.employeeId === id);

        return employee
            ? `${employee.firstName} ${employee.lastName}`
            : "Unknown employee";
    }

    return (
        <div>
            <h1>Holiday Accounts</h1>
            <p>View and manage employee holiday balances.</p>

            {session.role === "Accounting" && (
            <section className="employee-form">
                <h2>Create Holiday Account</h2>

                <form onSubmit={handleSubmit}>
                    <div className="form-grid">
                        <label>
                            Employee
                            <select
                                value={employeeId}
                                onChange={(event) => setEmployeeId(event.target.value)}
                                required
                            >
                                <option value="">Select an employee</option>
                                {employees.map((employee) => (
                                    <option key={employee.employeeId} value={employee.employeeId}>
                                        {employee.firstName} {employee.lastName}
                                    </option>
                                ))}
                            </select>
                        </label>

                        <label>
                            Account Type
                            <select
                                value={accountType}
                                onChange={(event) => {
                                    const nextAccountType = event.target.value;
                                    setAccountType(nextAccountType);
                                    setBalance(nextAccountType === "1" ? "37" : "185");
                                }}
                            >
                                <option value="0">Weeks 1–5</option>
                                <option value="1">Week 6</option>
                            </select>
                        </label>

                        <label>
                            Initial Balance
                            <input
                                type="number"
                                min="0"
                                max="1000"
                                step={accountType === "1" ? "0.25" : "0.5"}
                                value={balance}
                                onChange={(event) => setBalance(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Earning Period Start
                            <input
                                type="date"
                                value={earningPeriodStart}
                                onChange={(event) => setEarningPeriodStart(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Earning Period End
                            <input
                                type="date"
                                value={earningPeriodEnd}
                                onChange={(event) => setEarningPeriodEnd(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Usage Period Start
                            <input
                                type="date"
                                value={usagePeriodStart}
                                onChange={(event) => setUsagePeriodStart(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Usage Period End
                            <input
                                type="date"
                                value={usagePeriodEnd}
                                onChange={(event) => setUsagePeriodEnd(event.target.value)}
                                required
                            />
                        </label>
                    </div>

                    <button type="submit">Create Holiday Account</button>
                </form>

                {error && <p className="error-message">{error}</p>}
                {success && <p className="success-message">{success}</p>}
            </section>
            )}

            <section className="employee-list">
                <h2>Holiday Account Overview</h2>

                {loading ? (
                    <p>Loading holiday accounts...</p>
                ) : accounts.length === 0 ? (
                    <p>No holiday accounts have been created yet.</p>
                ) : (
                    <table>
                        <thead>
                        <tr>
                            <th>Employee</th>
                            <th>Account Type</th>
                            <th>Balance</th>
                            <th>Earning Period</th>
                            <th>Usage Period</th>
                        </tr>
                        </thead>

                        <tbody>
                        {accounts.map((account) => (
                            <tr key={account.holidayAccountId}>
                                <td>{getEmployeeName(account.employeeId)}</td>
                                <td>{getAccountTypeName(account.accountType)}</td>
                                <td>
                                    {account.balance ?? 0} {account.accountType === 0 ? "hours" : "hours"}
                                </td>
                                <td>{account.earningPeriodStart} – {account.earningPeriodEnd}</td>
                                <td>{account.usagePeriodStart} – {account.usagePeriodEnd}</td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                )}
            </section>
        </div>
    );
}

function HolidayRequests({ session }: { session: AuthSession }) {
    const [employees, setEmployees] = useState<EmployeeResponse[]>([]);
    const [requests, setRequests] = useState<HolidayRequestResponse[]>([]);

    const [employeeId, setEmployeeId] = useState("");
    const [accountType, setAccountType] = useState("0");
    const [startDate, setStartDate] = useState("");
    const [endDate, setEndDate] = useState("");
    const [reviewerId, setReviewerId] = useState("");

    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");
    const [actionLoading, setActionLoading] = useState(false);

    async function loadData() {
        try {
            if (session.role !== "Accounting") {
                const requestResponse =
                    await api.request<HolidayRequestResponse[], unknown>({
                        secure: true,
                        path: `/api/holidayrequests/employee/${session.employeeId}`,
                        format: "json"
                    });

                setError("");
                setEmployees([{
                    employeeId: session.employeeId,
                    firstName: session.username,
                    lastName: ""
                }]);
                setRequests(requestResponse.data);
                setEmployeeId(session.employeeId);
                setLoading(false);
                return;
            }

            const [employeeResponse, requestResponse] = await Promise.all([
                api.api.employeesList(),
                api.api.holidayRequestsList()
            ]);

            setError("");
            setEmployees(employeeResponse.data);
            setRequests(requestResponse.data);
        } catch (error) {
            console.error(error);
            setError("Could not load holiday requests. Check that the API is running.");
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void Promise.resolve().then(() => loadData());
    }, []);

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");
        setSuccess("");

        try {
            await api.api.holidayRequestsCreate({
                employeeId,
                accountType: Number(accountType) as HolidayAccountType,
                startDate,
                endDate
            });

            setSuccess("Holiday request submitted successfully.");
            setEmployeeId("");
            setAccountType("0");
            setStartDate("");
            setEndDate("");

            await loadData();
        } catch (error) {
            console.error(error);
            setError("Could not submit the holiday request. Check the dates, account and existing requests.");
        }
    }

    async function reviewRequest(
        requestId: string,
        decision: "approve" | "reject"
    ) {
        if (!reviewerId) {
            setError("Please select the employee reviewing this request.");
            return;
        }

        setError("");
        setSuccess("");
        setActionLoading(true);

        try {
            const reviewData = {
                reviewedByEmployeeId: reviewerId
            };

            if (decision === "approve") {
                await api.api.holidayRequestsApproveUpdate(requestId, reviewData);
                setSuccess("Holiday request approved.");
            } else {
                await api.api.holidayRequestsRejectUpdate(requestId, reviewData);
                setSuccess("Holiday request rejected.");
            }

            await loadData();
        } catch (error) {
            console.error(error);
            setError("Could not review the holiday request. Check the account balance and request details.");
        } finally {
            setActionLoading(false);
        }
    }

    async function cancelRequest(requestId: string) {
        setError("");
        setSuccess("");
        setActionLoading(true);

        try {
            await api.api.holidayRequestsCancelUpdate(requestId);
            setSuccess("Holiday request cancelled.");
            await loadData();
        } catch (error) {
            console.error(error);
            setError("Could not cancel the holiday request.");
        } finally {
            setActionLoading(false);
        }
    }

    function getEmployeeName(id?: string) {
        const employee = employees.find((item) => item.employeeId === id);

        return employee
            ? `${employee.firstName} ${employee.lastName}`
            : "Unknown employee";
    }

    function getAccountTypeName(type?: number) {
        switch (type) {
            case 0:
                return "Weeks 1–5";
            case 1:
                return "Week 6";
            default:
                return "Unknown";
        }
    }

    function getStatusName(status?: number) {
        switch (status) {
            case 0:
                return "Pending";
            case 1:
                return "Approved";
            case 2:
                return "Rejected";
            case 3:
                return "Cancelled";
            default:
                return "Unknown";
        }
    }

    return (
        <div>
            <h1>Holiday Requests</h1>
            <p>Submit, review and manage employee holiday requests.</p>

            <section className="employee-form">
                <h2>Submit Holiday Request</h2>

                <form onSubmit={handleSubmit}>
                    <div className="form-grid">
                        <label>
                            Employee
                            <select
                                value={employeeId}
                                onChange={(event) => setEmployeeId(event.target.value)}
                                required
                            >
                                <option value="">Select an employee</option>
                                {employees.map((employee) => (
                                    <option key={employee.employeeId} value={employee.employeeId}>
                                        {employee.firstName} {employee.lastName}
                                    </option>
                                ))}
                            </select>
                        </label>

                        <label>
                            Holiday Account
                            <select
                                value={accountType}
                                onChange={(event) => setAccountType(event.target.value)}
                                required
                            >
                                <option value="0">Weeks 1–5</option>
                                <option value="1">Week 6</option>
                            </select>
                        </label>

                        <label>
                            Start Date
                            <input
                                type="date"
                                value={startDate}
                                onChange={(event) => setStartDate(event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            End Date
                            <input
                                type="date"
                                value={endDate}
                                onChange={(event) => setEndDate(event.target.value)}
                                min={startDate || undefined}
                                required
                            />
                        </label>
                    </div>

                    <button type="submit">Submit Holiday Request</button>
                </form>
            </section>

            {session.role === "Accounting" && (
            <section className="employee-form">
                <h2>Review Settings</h2>
                <label>
                    Reviewing Employee
                    <select
                        value={reviewerId}
                        onChange={(event) => setReviewerId(event.target.value)}
                    >
                        <option value="">Select a reviewer</option>
                        {employees.map((employee) => (
                            <option key={employee.employeeId} value={employee.employeeId}>
                                {employee.firstName} {employee.lastName}
                            </option>
                        ))}
                    </select>
                </label>
                <p>Select the employee responsible for approving or rejecting requests.</p>
            </section>
            )}

            <section className="employee-list">
                <h2>Holiday Request Overview</h2>

                {loading ? (
                    <p>Loading holiday requests...</p>
                ) : requests.length === 0 ? (
                    <p>No holiday requests have been submitted yet.</p>
                ) : (
                    <table>
                        <thead>
                        <tr>
                            <th>Employee</th>
                            <th>Account</th>
                            <th>Start Date</th>
                            <th>End Date</th>
                            <th>Submitted</th>
                            <th>Status</th>
                            <th>Actions</th>
                        </tr>
                        </thead>

                        <tbody>
                        {requests.map((request) => (
                            <tr key={request.holidayRequestId}>
                                <td>{getEmployeeName(request.employeeId)}</td>
                                <td>{getAccountTypeName(request.accountType)}</td>
                                <td>{request.startDate}</td>
                                <td>{request.endDate}</td>
                                <td>
                                    {request.submittedAt
                                        ? new Date(request.submittedAt).toLocaleDateString()
                                        : "—"}
                                </td>
                                <td>{getStatusName(request.status)}</td>
                                <td>
                                    {request.status === 0 && (
                                        <div className="request-actions">
                                            <button
                                                type="button"
                                                disabled={actionLoading}
                                                onClick={() => {
                                                    if (request.holidayRequestId) {
                                                        void reviewRequest(
                                                            request.holidayRequestId,
                                                            "approve"
                                                        );
                                                    }
                                                }}
                                            >
                                                Approve
                                            </button>

                                            <button
                                                type="button"
                                                disabled={actionLoading}
                                                onClick={() => {
                                                    if (request.holidayRequestId) {
                                                        void reviewRequest(
                                                            request.holidayRequestId,
                                                            "reject"
                                                        );
                                                    }
                                                }}
                                            >
                                                Reject
                                            </button>

                                            <button
                                                type="button"
                                                disabled={actionLoading}
                                                onClick={() => {
                                                    if (request.holidayRequestId) {
                                                        void cancelRequest(
                                                            request.holidayRequestId
                                                        );
                                                    }
                                                }}
                                            >
                                                Cancel
                                            </button>
                                        </div>
                                    )}
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                )}
            </section>

            {error && <p className="error-message">{error}</p>}
            {success && <p className="success-message">{success}</p>}
        </div>
    );
}

function App() {
    const [session, setSession] = useState<AuthSession | null>(
        () => loadStoredSession()
    );

    function handleLogin(loginResponse: AuthSession) {
        api.setSecurityData(loginResponse.token);
        localStorage.setItem(
            SESSION_STORAGE_KEY,
            JSON.stringify(loginResponse)
        );
        setSession(loginResponse);
    }

    function handleLogout() {
        api.setSecurityData(null);
        localStorage.removeItem(SESSION_STORAGE_KEY);
        setSession(null);
    }

    return (
        <BrowserRouter>
            <div className="app">
                {!session ? (
                    <Login onLogin={handleLogin} />
                ) : (
                    <>
                        <header className="header">
                            <h2>Absence Resource Planning</h2>
                            <div>
                                <span>
                                    {session.username} ({session.role})
                                </span>
                                <button type="button" onClick={handleLogout}>
                                    Logout
                                </button>
                            </div>
                        </header>

                        <nav className="navigation">
                            <NavLink to="/">Dashboard</NavLink>
                            {session.role === "Accounting" && (
                                <NavLink to="/employees">Employees</NavLink>
                            )}
                            {session.role === "Accounting" && (
                                <NavLink to="/administration">Administration</NavLink>
                            )}
                            <NavLink to="/holiday-accounts">Holiday Accounts</NavLink>
                            <NavLink to="/holiday-requests">Holiday Requests</NavLink>
                        </nav>

                        <main className="content">
                            <Routes>
                                <Route path="/" element={<Dashboard session={session} />} />
                                {session.role === "Accounting" && (
                                    <Route path="/employees" element={<Employees />} />
                                )}
                                {session.role === "Accounting" && (
                                    <Route
                                        path="/administration"
                                        element={<Administration />}
                                    />
                                )}
                                <Route
                                    path="/holiday-accounts"
                                    element={<HolidayAccounts session={session} />}
                                />
                                <Route
                                    path="/holiday-requests"
                                    element={<HolidayRequests session={session} />}
                                />
                            </Routes>
                        </main>
                    </>
                )}
            </div>
        </BrowserRouter>
    );
}

export default App;
