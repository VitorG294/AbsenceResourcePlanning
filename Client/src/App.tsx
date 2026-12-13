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
    baseUrl: "http://localhost:5091",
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

    return (
        <main className="content">
            <section className="employee-form">
                <h1>Absence Resource Planning</h1>
                <h2>Login</h2>
                <p>Sign in with your employee account to continue.</p>

                <form onSubmit={handleSubmit}>
                    <div className="form-grid">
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
                            Password
                            <input
                                type="password"
                                value={password}
                                onChange={(event) => setPassword(event.target.value)}
                                autoComplete="current-password"
                                required
                            />
                        </label>
                    </div>

                    <button type="submit" disabled={loading}>
                        {loading ? "Logging in..." : "Login"}
                    </button>
                </form>

                {error && <p className="error-message">{error}</p>}
            </section>
        </main>
    );
}

function Dashboard() {
    return (
        <div>
            <h1>Dashboard</h1>
            <p>Welcome to the Absence Resource Planning System.</p>
        </div>
    );
}

function Employees() {
    const [employees, setEmployees] = useState<EmployeeResponse[]>([]);
    const [firstName, setFirstName] = useState("");
    const [lastName, setLastName] = useState("");
    const [email, setEmail] = useState("");
    const [employmentStartDate, setEmploymentStartDate] = useState("");
    const [employmentEndDate, setEmploymentEndDate] = useState("");
    const [isHourlyPaid, setIsHourlyPaid] = useState(false);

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
                employmentStartDate,
                employmentEndDate: employmentEndDate || null,
                isHourlyPaid
            });

            setFirstName("");
            setLastName("");
            setEmail("");
            setEmploymentStartDate("");
            setEmploymentEndDate("");
            setIsHourlyPaid(false);

            setSuccess("Employee created successfully.");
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

function HolidayAccounts() {
    const [employees, setEmployees] = useState<EmployeeResponse[]>([]);
    const [accounts, setAccounts] = useState<HolidayAccount[]>([]);

    const [employeeId, setEmployeeId] = useState("");
    const [accountType, setAccountType] = useState("0");
    const [balance, setBalance] = useState("25");
    const [earningPeriodStart, setEarningPeriodStart] = useState("");
    const [earningPeriodEnd, setEarningPeriodEnd] = useState("");
    const [usagePeriodStart, setUsagePeriodStart] = useState("");
    const [usagePeriodEnd, setUsagePeriodEnd] = useState("");

    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");

    async function loadHolidayAccounts() {
        try {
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
            setBalance("25");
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
                                onChange={(event) => setAccountType(event.target.value)}
                            >
                                <option value="0">Weeks 1–5</option>
                                <option value="1">Week 6</option>
                            </select>
                        </label>

                        <label>
                            Initial Balance (Days)
                            <input
                                type="number"
                                min="0"
                                max="1000"
                                step="0.5"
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
                                <td>{account.balance ?? 0} days</td>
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

function HolidayRequests() {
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
                            <NavLink to="/employees">Employees</NavLink>
                            <NavLink to="/holiday-accounts">Holiday Accounts</NavLink>
                            <NavLink to="/holiday-requests">Holiday Requests</NavLink>
                        </nav>

                        <main className="content">
                            <Routes>
                                <Route path="/" element={<Dashboard />} />
                                <Route path="/employees" element={<Employees />} />
                                <Route path="/holiday-accounts" element={<HolidayAccounts />} />
                                <Route path="/holiday-requests" element={<HolidayRequests />} />
                            </Routes>
                        </main>
                    </>
                )}
            </div>
        </BrowserRouter>
    );
}

export default App;
