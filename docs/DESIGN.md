# Expense Manager: Design Document

This document is the source of truth. If the code disagrees with it, the code is wrong.

## Model
- **Expense:** Id, Description, Amount (decimal, rand), Category, Date, Status
- **Categories:** Travel, Meals, Office, Software, Training
- **Roles:** Employee, TeamLead, Manager
- **Status flow:** Pending → Approved → Reimbursed, or Pending → Rejected. No other moves.

## Components
| Class | Job |
|---|---|
| ExpenseService | Validation and workflow (needs a repository and an IClock) |
| ReportService | Totals, averages, budgets, CSV |
| CostSplitter | Splits a cost between people |
| InMemoryExpenseRepository | Storage for unit tests |
| JsonExpenseRepository | File storage for integration tests |

## Scenarios
Assume today is 2026-06-15 unless stated.

### Submit (S)
| ID | Given / When | Expected |
|---|---|---|
| S1 | Valid input | Saved as Pending with an Id |
| S2 | Description null, empty or spaces | ArgumentException |
| S3 | Description has outer spaces | Stored trimmed |
| S4 | Trimmed length 100 / 101 | Accepted / ArgumentException |
| S5 | Amount 0.01 | Accepted |
| S6 | Amount 0 or negative | ArgumentOutOfRangeException |
| S7 | Date today or past | Accepted |
| S8 | Date tomorrow | ArgumentOutOfRangeException |

### Workflow (W)
| ID | Given / When | Expected |
|---|---|---|
| W1 | TeamLead or Manager approves a Pending expense up to and including 5000.00 | Approved |
| W2 | TeamLead approves 5000.01 or more | UnauthorizedAccessException |
| W3 | Manager approves 5000.01 or more | Approved |
| W4 | Employee approves or rejects | UnauthorizedAccessException |
| W5 | Approve or reject a non-Pending expense | InvalidOperationException |
| W6 | Reimburse an Approved expense | Reimbursed |
| W7 | Reimburse Pending, Rejected or Reimbursed | InvalidOperationException |
| W8 | Delete Pending / any other status | Removed / InvalidOperationException |
| W9 | Any action on an unknown Id | KeyNotFoundException |

### Reports (R)
All monthly figures use both year and month, and exclude Rejected expenses.

| ID | Given / When | Expected |
|---|---|---|
| R1 | Expenses in June 2025 and June 2026 | June 2026 total counts only 2026 |
| R2 | A Rejected expense in the month | Not counted |
| R3 | Average | 2 decimals, midpoints round away from zero (10.00 and 10.01 → 10.01) |
| R4 | No expenses in the month | Total 0, average 0, empty category list |
| R5 | Totals by category | Highest total first |
| R6 | Spend below 80% of limit | Ok |
| R7 | Spend from 80% up to and including 100% | Warning |
| R8 | Spend above 100% | Exceeded |
| R9 | Budget limit 0 or less | ArgumentOutOfRangeException |

### Split (C)
| ID | Given / When | Expected |
|---|---|---|
| C1 | 90.00 between 3 | 30.00 each |
| C2 | 100.00 between 3 | 33.34, 33.33, 33.33 |
| C3 | Any valid split | Shares add up exactly to the amount; extra cents go to the first people, one each |
| C4 | Amount 0 or less, or people below 1 | ArgumentOutOfRangeException |

### Persistence and export (P), integration tests
| ID | Given / When | Expected |
|---|---|---|
| P1 | Add, then open a new repository on the same file | All fields unchanged |
| P2 | Approve, reject or reimburse, then reload | New status kept |
| P3 | Delete, then reload | Expense is gone |
| P4 | Add three, delete the second, add another | New Id is 4; Ids are never duplicated |
| P5 | Delete the newest, then add (also after reload) | The deleted Id is not reused |
| P6 | CSV export | Header `Id,Date,Category,Description,Amount,Status`, rows ordered by Id |
| P7 | CSV amounts and dates | 2 decimals with a dot; yyyy-MM-dd |
| P8 | Description contains a comma, quote or newline | Field wrapped in quotes; inner quotes doubled |
