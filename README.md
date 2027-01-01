# CondoScope

CondoScope is a condominium account-management application for maintaining unit records, owners, assessments, payments, balances, and account statements.

## Overview

The application provides a single place to manage the financial information associated with a condominium. It tracks how much each unit is charged, how much has been paid, and the resulting balance. Information is presented through an interactive dashboard and a set of focused management screens.

CondoScope is designed for small condominium organizations that need to:

- Maintain an inventory of units and their current owners
- Schedule regular and special charges
- Record payments received for units
- Review outstanding balances and collection activity
- Produce unit-level account statements
- Monitor payment status by month

## Main Features

### Dashboard

The Dashboard summarizes the condominium's overall account position, including:

- Total number of units
- Total payments collected
- Outstanding balance
- Collection percentage
- Monthly, reserve, and other charges assessed
- Current owner and unit account status

A collection chart separates collected payments from outstanding balances. Owner records are also grouped by status: Paid, Outstanding, or Credit.

### Units

The Units screen maintains the condominium unit register. Each unit has:

- A unit number
- An address
- A current owner

Units can be added, updated, or removed. Removing a unit also removes the unit's related account associations.

### Owners

The Owners screen stores contact and unit-assignment information, including:

- Owner name
- Unit
- Address
- Email address
- Phone number

Owners can be assigned to units and their details can be maintained over time. Unit ownership history and current ownership are handled through unit-owner associations.

### Changing owners

Use **Transfer ownership** on the Units screen when a unit is sold. Enter the new owner and the closing date.

- Charges due before the closing date stay with the seller. Charges due on or after it go to the buyer. Nothing is prorated.
- Payments go by their date. When a seller pays after closing, choose them under **Whose Payment**.
- The buyer starts at zero. A seller who still owes, or has a credit, keeps their own row on the Dashboard and Accounts Receivable, and their own statement. Monthly Status lists them only for years in which they were charged.
- Deleting the new owner undoes the transfer. If any payment is marked as theirs, clear **Whose Payment** on it first. A former owner cannot be deleted.

### Fee Schedule

The Fee Schedule records charges that become part of a unit's account. A charge includes:

- A due date
- A description
- An amount
- A category
- A unit scope

Charges are classified as:

- **Condo Fee** - recurring condominium assessments
- **Reserve Fee** - reserve-fund assessments
- **Other Fee** - special or miscellaneous charges

A fee can apply to every unit or to one specific unit. Units that have been deleted are not charged.

#### Recurring fees

A recurring fee posts its charges automatically, monthly, quarterly or yearly. It has a first charge date and an optional end date. Each charge is named after its month, such as "March Condo Fees".

- Charges post 7 days before they are due. They do not count towards a balance until the due date.
- Editing a recurring fee changes future charges only. Charges already posted keep their amount.
- The first charge date and frequency are fixed once a charge has posted.
- Ending a recurring fee stops charges after the chosen day. An ended fee cannot be reopened.
- Ending or deleting a recurring fee removes charges that are not due yet. Charges already due stay.
- A posted charge that is deleted on its own is not posted again.

The application checks every hour, using the server's time zone. If it was off when a charge should have posted, the charge posts at the next start.

### Payments

The Payments screen records money received for a unit. Each payment can contain:

- Payment date
- Unit
- Amount
- Payment method
- Reference
- Notes

Supported payment methods include cheque, e-transfer, bank draft, cash, and other.

Payments can be added, edited, or deleted. Because balances and statements are calculated from recorded charges and payments, updates are reflected across the application.

### Accounts Receivable

Accounts Receivable presents a ledger for each unit. The ledger separates:

- Condo fees
- Reserve-fund charges
- Other charges
- Total charges
- Payments received
- Current balance

The account status is calculated from the balance:

- **Paid** when the balance is zero
- **Outstanding** when charges exceed payments
- **Credit** when payments exceed charges

Only charges due on or before the current date are included in the ledger.

### Monthly Status

Monthly Status shows the payment status of each unit for every month in the current calendar year.

A charge is shown as:

- **Paid** when it is settled within five days of its due date
- **Late** when it is settled more than five days after its due date
- **Not Paid** when it has not been settled

Future-dated charges do not affect a monthly status. When a unit has multiple charges in a month, the worst applicable status is used for that month.

Payments are applied to charges in due-date order. This allocation determines whether the associated charge is paid or late for monthly reporting.

### Unit Statements

The Unit Statement screen creates an account statement for a selected unit. The statement includes:

- Unit and owner details
- Owner contact information
- Current account balance
- Account status
- Last payment date and amount
- A chronological list of charges and payments
- The running balance after each account activity

Statements can be viewed in the application or printed as a PDF document.

## Application Behavior

CondoScope uses a local SQLite database to retain unit, owner, charge, and payment information.

The application follows a layered design:

- **Blazor interactive components** present the user interface
- **Application queries and commands** implement account-management operations
- **Domain entities** define units, owners, charges, payments, and their rules
- **Persistence repositories** read and update SQLite data

The UI uses interactive server-side Blazor components. MudBlazor provides the application's tables, dialogs, navigation, charts, alerts, and buttons. MediatR separates page interactions from application operations, and QuestPDF generates printable unit statements.

## Typical Account Flow

1. Create the condominium units.
2. Add owners and assign each owner to a unit.
3. Schedule condo, reserve, and other charges.
4. Record payments against the appropriate units.
5. Review collection totals and balances on the Dashboard or Accounts Receivable screen.
6. Check monthly payment patterns.
7. Select a unit to review or print its complete account statement.
