# Shefaa (شفاء) — System Analysis, Architecture & Visual Documentation

This directory contains the complete visual documentation suite for **Shefaa (شفاء)** — the AI-powered surplus medicine redistribution, medical consultation, and urgent blood donation platform — prepared to satisfy the **DEPI (Digital Egypt Pioneers Initiative)** Software Analysis, Design & Documentation requirements (`QA-04` through `QA-23`).

> These diagrams come from the analysis and design phase. Some planned choices changed during the build (PostgreSQL instead of Azure SQL, .NET 10, Docker on a VPS instead of Azure). The architecture as built is in [project/architecture.png](project/architecture.png), and the ERD generated from the real schema is in [../database/](../database/).

> **Deliverables Included:** **46 High-Resolution PNG Diagrams & Specifications** organized under [`docs/diagrams/`](diagrams/).

---

## DEPI Project Infographic (`QA-23`)

![Shefaa DEPI Project Infographic](diagrams/00-Dashboard-and-Inventory/DEPI-Infographic-Shefaa.png)

---

## DEPI Ministry Deliverable Compliance Matrix

| DEPI Task ID | Required Deliverable | Status | Folder Location |
| :--- | :--- | :--- | :--- |
| `QA-04` | Functional & Non-Functional Requirements + Stakeholder Analysis | Covered | [`diagrams/02-Requirements/`](diagrams/02-Requirements/) |
| `QA-05` | UML Use Case Diagram (Actors, Boundaries, `<<include>>`/`<<extend>>`) | Covered | [`diagrams/03-UML/01-Use-Case/`](diagrams/03-UML/01-Use-Case/) |
| `QA-06` | Data Flow Diagrams (DFD Level 0, Level 1, Level 2) | Covered | [`diagrams/05-Data-Flow-DFD/`](diagrams/05-Data-Flow-DFD/) |
| `QA-07` | UML Activity Diagrams (Core Business Workflows) | Covered | [`diagrams/03-UML/03-Activity-Diagrams/`](diagrams/03-UML/03-Activity-Diagrams/) |
| `QA-08` | UML Sequence Diagrams (Key End-to-End Scenarios) | Covered | [`diagrams/03-UML/02-Sequence-Diagrams/`](diagrams/03-UML/02-Sequence-Diagrams/) |
| `QA-09` | UML State Diagrams (`DonationListing`, `Verification & BloodRequest`, `Consultation`) | Covered | [`diagrams/03-UML/04-State-Diagrams/`](diagrams/03-UML/04-State-Diagrams/) |
| `QA-10` | UML Class Diagrams (Data, Service Logic & API Layers) | Covered | [`diagrams/03-UML/05-Class-Diagrams/`](diagrams/03-UML/05-Class-Diagrams/) |
| `QA-11 / QA-12` | ERD, Logical & Physical Database Schema + Normalization | Covered | [`diagrams/04-Database/`](diagrams/04-Database/) |
| `QA-13..15` | User Journeys, Screens Inventory & UI/UX Wireframe Specs | Covered | [`diagrams/07-UI-UX/`](diagrams/07-UI-UX/) |
| `QA-16` | Organized Upload to GitHub `/docs` with Categorized Diagram Folders | Covered | [`docs/diagrams/`](diagrams/) |
| `QA-17` | System Architecture, Component & Cloud Deployment Diagrams | Covered | [`diagrams/06-System-Architecture/`](diagrams/06-System-Architecture/) & [`03-UML/06-Component-and-Deployment/`](diagrams/03-UML/06-Component-and-Deployment/) |
| `QA-20 / QA-22` | CI/CD Pipeline, Testing Strategy Matrix & Traceability Validation Report | Covered | [`diagrams/08-DevOps-QA-and-Reports/`](diagrams/08-DevOps-QA-and-Reports/) |
| `QA-23` | Single-Slide 16:9 DEPI Project Infographic (`2560x1440`) | Covered | [`DEPI-Infographic-Shefaa.png`](diagrams/00-Dashboard-and-Inventory/DEPI-Infographic-Shefaa.png) |

---

## Complete Diagram Directory

### `00-Dashboard-and-Inventory` (3 files — `QA-16 / QA-23`)
_Project Overview Infographic, Documentation Dashboard & Visual Inventory_

- [DASHBOARD-index.png](diagrams/00-Dashboard-and-Inventory/DASHBOARD-index.png)
- [DEPI-Infographic-Shefaa.png](diagrams/00-Dashboard-and-Inventory/DEPI-Infographic-Shefaa.png)
- [INV-001-diagram-inventory.png](diagrams/00-Dashboard-and-Inventory/INV-001-diagram-inventory.png)

### `01-Project-Management` (7 files — `WBS / Timeline / PM`)
_Work Breakdown Structure, Timeline, Gantt Chart, Milestones & Risk Matrix_

- [PM-001-project-timeline.png](diagrams/01-Project-Management/PM-001-project-timeline.png)
- [PM-002-gantt-chart.png](diagrams/01-Project-Management/PM-002-gantt-chart.png)
- [PM-003-work-breakdown-structure.png](diagrams/01-Project-Management/PM-003-work-breakdown-structure.png)
- [PM-004-milestones-roadmap.png](diagrams/01-Project-Management/PM-004-milestones-roadmap.png)
- [PM-005-team-roles-raci.png](diagrams/01-Project-Management/PM-005-team-roles-raci.png)
- [PM-006-risk-assessment-matrix.png](diagrams/01-Project-Management/PM-006-risk-assessment-matrix.png)
- [PM-007-project-kpis-dashboard.png](diagrams/01-Project-Management/PM-007-project-kpis-dashboard.png)

### `02-Requirements` (3 files — `QA-04`)
_Stakeholder Matrix, Functional Requirements Map (52 FRs) & User Story Map_

- [REQ-001-stakeholder-actor-map.png](diagrams/02-Requirements/REQ-001-stakeholder-actor-map.png)
- [REQ-002-functional-requirements-matrix.png](diagrams/02-Requirements/REQ-002-functional-requirements-matrix.png)
- [REQ-003-user-story-map.png](diagrams/02-Requirements/REQ-003-user-story-map.png)

### `03-UML/01-Use-Case` (1 files — `QA-05`)
_Use Case Diagram (16 Use Cases & 6 Actors)_

- [UML-001-use-case-diagram.png](diagrams/03-UML/01-Use-Case/UML-001-use-case-diagram.png)

### `03-UML/02-Sequence-Diagrams` (5 files — `QA-08`)
_Sequence Diagrams (Auth, Listing, Handover, Consultation, Blood Request)_

- [UML-002-sequence-auth.png](diagrams/03-UML/02-Sequence-Diagrams/UML-002-sequence-auth.png)
- [UML-003-sequence-create-listing.png](diagrams/03-UML/02-Sequence-Diagrams/UML-003-sequence-create-listing.png)
- [UML-004-sequence-handover.png](diagrams/03-UML/02-Sequence-Diagrams/UML-004-sequence-handover.png)
- [UML-005-sequence-consultation.png](diagrams/03-UML/02-Sequence-Diagrams/UML-005-sequence-consultation.png)
- [UML-006-sequence-blood-request.png](diagrams/03-UML/02-Sequence-Diagrams/UML-006-sequence-blood-request.png)

### `03-UML/03-Activity-Diagrams` (5 files — `QA-07`)
_Activity Diagrams (Create Listing, Handover, Consultation, Blood, Verification)_

- [UML-007-activity-create-listing.png](diagrams/03-UML/03-Activity-Diagrams/UML-007-activity-create-listing.png)
- [UML-008-activity-handover.png](diagrams/03-UML/03-Activity-Diagrams/UML-008-activity-handover.png)
- [UML-009-activity-consultation.png](diagrams/03-UML/03-Activity-Diagrams/UML-009-activity-consultation.png)
- [UML-010-activity-blood-request.png](diagrams/03-UML/03-Activity-Diagrams/UML-010-activity-blood-request.png)
- [UML-011-activity-verification.png](diagrams/03-UML/03-Activity-Diagrams/UML-011-activity-verification.png)

### `03-UML/04-State-Diagrams` (3 files — `QA-09`)
_State Machine Diagrams (DonationListing, Verification, BloodRequest, Consultation)_

- [UML-012-state-donation-listing.png](diagrams/03-UML/04-State-Diagrams/UML-012-state-donation-listing.png)
- [UML-013-state-verification-blood.png](diagrams/03-UML/04-State-Diagrams/UML-013-state-verification-blood.png)
- [UML-019-state-consultation.png](diagrams/03-UML/04-State-Diagrams/UML-019-state-consultation.png)

### `03-UML/05-Class-Diagrams` (3 files — `QA-10`)
_Class Diagrams (Data Access, Business Logic Services, API Presentation & Jobs)_

- [UML-014-class-data-access.png](diagrams/03-UML/05-Class-Diagrams/UML-014-class-data-access.png)
- [UML-015-class-business-logic.png](diagrams/03-UML/05-Class-Diagrams/UML-015-class-business-logic.png)
- [UML-016-class-presentation-jobs.png](diagrams/03-UML/05-Class-Diagrams/UML-016-class-presentation-jobs.png)

### `03-UML/06-Component-and-Deployment` (2 files — `QA-17`)
_N-Tier Component Architecture & Azure Cloud Deployment Topology_

- [UML-017-component-diagram.png](diagrams/03-UML/06-Component-and-Deployment/UML-017-component-diagram.png)
- [UML-018-deployment-diagram.png](diagrams/03-UML/06-Component-and-Deployment/UML-018-deployment-diagram.png)

### `04-Database` (4 files — `QA-11 / QA-12`)
_ERD (19 Entities), Logical Relational Schema, Physical Azure SQL Schema & Normalization_

- [DB-001-database-erd.png](diagrams/04-Database/DB-001-database-erd.png)
- [DB-002-logical-relational-schema.png](diagrams/04-Database/DB-002-logical-relational-schema.png)
- [DB-003-physical-database-schema.png](diagrams/04-Database/DB-003-physical-database-schema.png)
- [DB-004-normalization-integrity-map.png](diagrams/04-Database/DB-004-normalization-integrity-map.png)

### `05-Data-Flow-DFD` (4 files — `QA-06`)
_Data Flow Diagrams (Level 0 Context, Level 1 Core Processes, Level 2 Handover & Triage)_

- [DFD-001-context-diagram.png](diagrams/05-Data-Flow-DFD/DFD-001-context-diagram.png)
- [DFD-002-level-1-decomposition.png](diagrams/05-Data-Flow-DFD/DFD-002-level-1-decomposition.png)
- [DFD-003-level-2-listings.png](diagrams/05-Data-Flow-DFD/DFD-003-level-2-listings.png)
- [DFD-004-level-2-handover-chat.png](diagrams/05-Data-Flow-DFD/DFD-004-level-2-handover-chat.png)

### `06-System-Architecture` (1 files — `QA-17`)
_End-to-End Clean N-Tier + Semantic Kernel AI Architecture_

- [ARCH-001-system-architecture.png](diagrams/06-System-Architecture/ARCH-001-system-architecture.png)

### `07-UI-UX` (2 files — `QA-13 / QA-14 / QA-15`)
_Screens Inventory, User Sitemap & Core UI/UX Wireframe Specifications_

- [UI-001-screens-inventory-sitemap.png](diagrams/07-UI-UX/UI-001-screens-inventory-sitemap.png)
- [UI-002-core-wireframes-specification.png](diagrams/07-UI-UX/UI-002-core-wireframes-specification.png)

### `08-DevOps-QA-and-Reports` (3 files — `QA-20 / QA-22`)
_GitHub Actions CI/CD Pipeline, Testing Strategy Matrix & Traceability Audit_

- [DEV-001-devops-ci-cd-pipeline.png](diagrams/08-DevOps-QA-and-Reports/DEV-001-devops-ci-cd-pipeline.png)
- [QA-001-testing-strategy-matrix.png](diagrams/08-DevOps-QA-and-Reports/QA-001-testing-strategy-matrix.png)
- [VAL-001-validation-audit-report.png](diagrams/08-DevOps-QA-and-Reports/VAL-001-validation-audit-report.png)
