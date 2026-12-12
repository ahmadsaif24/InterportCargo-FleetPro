# FleetPro | Freight quotation management

**[Interport Cargo Services](https://www.interportcargo.com.au/) · Queensland University of Technology · Industry capstone**

[Launch the interactive demo](https://interportcargo-fleetpro.netlify.app/) · [Explore the C# code](#code-guide) · [Run locally](src/README.md) · [My contribution](#my-contribution)

FleetPro connects two sides of a freight quotation. A customer describes a shipment and requests a price. Staff review the requirements, prepare a quotation and send it back for the customer to accept or reject.

The original application was developed collaboratively for [Interport Cargo Services](https://www.interportcargo.com.au/). The [sanitised .NET 8 solution](src/) includes Razor Pages, business rules, SQL Server migrations and tests. The team’s original repository and commit history remain private. This case study describes the architecture and my work on the customer journey. The public demo adapts the original customer and staff layouts, INTERPORT branding and dashboard styles for a browser walkthrough.

> [!NOTE]
> The data shown is provided for demo purposes only and does not come from a production database.

![Customer dashboard showing sample freight requests at different stages](docs/dashboard.png)

## The business problem

A request describes the work a customer needs. A quotation describes the price staff are ready to offer. Those records move at different speeds. A customer may still be editing the shipment, and staff may need to revise a price before anyone sees it. FleetPro separates the two records so each side can see when it needs to act.

### Try a complete handover

[Open FleetPro](https://interportcargo-fleetpro.netlify.app/) to save a freight request, edit the shipment details and submit it for staff review.

![Save, edit and submit a freight quotation request](https://raw.githubusercontent.com/ahmadsaif24/ahmadsaif24.github.io/main/previews/fleetpro.gif)


1. On the **Customer** dashboard, choose **View requests → New Quotation Request**. Enter a route, container count and cargo type. Choose **Create Quotation Request** or save a draft to resume later.
2. Switch to **Staff**. In **Pending Validation**, review the request and accept it to prepare a quotation. Rejecting a request with a message lets the customer revise it.
3. Check the container counts. Enter a sample freight rate, add any extra charges or discounts and check the total in AUD. Choose **Save Draft** or **Send Quotation**.
4. Return to **Customer → Quotations** to review the price. Accept it to create a sample booking or reject it with a message. **Reset demo** restores the initial data.

[Open the staff dashboard](https://interportcargo-fleetpro.netlify.app/#staff)

![Staff quotation request dashboard with pending, rejected and accepted tabs](docs/staff.png)

| Staff prepares a price | Customer reviews the offer |
| --- | --- |
| [![Staff quotation form with shipment details](docs/prepare.png)](docs/prepare.png) | [![Customer quote with accept and reject actions](docs/review.png)](docs/review.png) |

## Code guide

### Follow a customer request through the .NET application

1. Start with [customer login](src/Pages/CustomerLogin.cshtml.cs) and the [request form](src/Pages/NewQuotationRequest.cshtml). The [page handler](src/Pages/NewQuotationRequest.cshtml.cs) loads the signed-in customer's details and saves a draft or submission.
2. Follow the request through the [EF Core repository](src/DataAccess/Repositories/EFQuotationRequestRepository.cs) to the [database context](src/DataAccess/Data/InterportCargoDbContext.cs) and [migrations](src/DataAccess/Migrations/).
3. See how staff [prepare a quotation](src/Pages/PrepareQuotation.cshtml.cs) using [discount suggestions](src/BusinessLogic/Services/DiscountSuggestionService.cs) and [quotation totals](src/BusinessLogic/Services/QuotationTotals.cs).
4. Review the [customer response handler](src/Pages/CustomerQuotationDetail.cshtml.cs) and [request tests](src/InterportCargoTest/NewQuotationRequestTests.cs).

The [startup code](src/Program.cs) wires up the repositories and services. The [original HR client](src/Application/Services/HrApiEmployeeIdentityService.cs) can run against [four demo staff accounts](src/fixtures/api/employees). The [local setup guide](src/README.md) includes database setup, test commands and development sign-in details.

### Explore the Netlify walkthrough

Follow a shipment from a customer request to a confirmed booking. These files run the public walkthrough in the browser.

| Start here | What to look for |
| --- | --- |
| [Request form](demo/requests.js) | How customers save a draft and submit shipment details |
| [Quotations](demo/quotations.js) | How staff prepare charges and discounts and customers respond to an offer |
| [Dashboards](demo/dashboards.js) | How the same records appear in customer and staff queues |
| [Sample records and state](demo/state.js) | How totals, status changes and session storage work |
| [Navigation](demo/router.js) | How a URL opens the right screen |
| [Templates](demo/index.html) and [styles](demo/portal.css) | How the portal layout and forms fit together |

## My contribution

**Muhammad Ahmad Saif · Software developer, customer workflows**

I worked on the customer journey from account creation through to quotation submission.

- Built the customer registration flow and persisted customer details in the database.
- Implemented login, dashboard redirection and logout. Updated the navigation so the sidebar appears for signed-in users.
- Added the dashboard activity section and styled the quotation dashboard.
- Built the customer's request list and new request form. Normalised the relationship between a customer and their quotation requests.
- Added unit tests for the quotation request flow, with the test changes reviewed in a separate pull request.

I use the staff side in this demo to show what happens after a customer submits a request. The original staff workflow was part of the wider team's work.

## Original application architecture

The diagram follows the page handlers, dependency registrations and database access in the .NET application. It shows logical responsibilities inside one ASP.NET Core application. The browser demo uses a separate implementation.

```mermaid
flowchart TD
  C[Customer browser] --> P[ASP.NET Core Razor Pages]
  S[Staff browser] --> P
  P --> H[Customer page handlers]
  P --> Q[Staff quotation handlers]
  H --> R[Customer and request repositories]
  H --> T[Quotation repository]
  Q --> T
  Q --> D[Discount suggestion service]
  H -->|Customer details| E[EF Core database context]
  R --> E
  T --> E
  E --> DB[(SQL Server)]
```

The request page uses the signed-in customer's identity when loading an existing request. It also reads customer details directly through the database context. When saving, it uses the request repository to insert a new record or update the existing one. The staff preparation page uses a quotation repository and a separate service for discount suggestions.

| Area | Technologies and purpose |
| --- | --- |
| Web application | C#, .NET 8, ASP.NET Core Razor Pages, server-side session state |
| Business logic | Domain entities, quotation rules and discount suggestions |
| Persistence | Entity Framework Core 8, SQL Server, repository interfaces and migrations |
| Local development | Docker Compose for SQL Server |
| Testing | MSTest, Moq and the EF Core in-memory provider |
| Delivery | Azure DevOps work items, Git feature branches and GitHub pull requests |

## Engineering decisions

| Challenge | Approach in the original application |
| --- | --- |
| Customers need to resume an incomplete request. | Separate draft and submit handlers share the save logic. Submission validates the form before changing the request to pending approval. |
| A customer can have several requests. | The customer relationship identifies the owner. Loading an existing request checks both the request ID and the customer ID. |
| An unfinished price should stay internal. | Staff save a draft separately from sending it. A sent quotation becomes available for the customer's decision. |
| The same form supports both creation and editing. | The save operation selects insert or update according to whether the request already exists. |

## Agile development and review

We planned work as user stories in Azure DevOps and grouped tasks into sprints. I linked commits to work items so a reviewer could follow a requirement into the implementation. Feature branches and pull requests kept each review focused.

For example, the customer login story went through PR **#5**. The customer quotation request story followed in PR **#10**, and its unit tests were added in PR **#14**. These references belong to the private capstone repository.

## Public demo implementation

The [demo](demo/) uses browser-ready HTML and CSS adapted from the original interface. JavaScript simulates the server-side page actions. It stores sample records in the current tab's session storage. Role switching is a walkthrough aid. It provides no authentication or access to the original system. Prices are entered manually. The walkthrough excludes real client records, authentication, automatic rate schedules, discount recommendations and private services.

To run the demo with Python 3, open a terminal in the repository root and run:

```sh
python -m http.server 8080 --directory demo
```

Open [localhost:8080](http://localhost:8080/). No database, credentials or package installation are required. [Netlify](netlify.toml) publishes only the demo directory. The [screenshot workflow](.github/workflows/screenshots.yml) renders the sample screens in Chrome when the demo changes.

## Team acknowledgements

The QUT capstone team included [@ahmadsaif24](https://github.com/ahmadsaif24), [@sin0207](https://github.com/sin0207) and [@NabilFaris20](https://github.com/NabilFaris20). Thank you to [Interport Cargo Services](https://www.interportcargo.com.au/) for the industry project and to the QUT teaching team for their guidance.
