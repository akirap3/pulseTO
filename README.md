# 📍 pulseTO — Toronto Neighborhood Liveability & Safety Analytics

A premium full-stack GIS analytics application designed to evaluate, rank, and visualize Toronto neighborhoods based on safety, transit mobility, educational assets, housing costs, and local amenities. It enables users to customize ranking priorities using dynamic weight sliders and inspect detailed metrics via a high-fidelity interactive map and slide-in drawer layout.

---

## 🚀 Key Features

### 1. Full-Screen GIS Mapping & Boundary Lock
*   **WGS84 GeoJSON Visualization**: Renders accurate municipal shape boundaries dynamically fetched from the **Toronto Open Data CKAN Portal**.
*   **Viewport Lock Constraints**: Restricts map panning and zooming (`minZoom: 11`, `maxZoom: 16`) to the expanded Toronto region with a rigid `maxBoundsViscosity: 1.0` boundary.
*   **Dynamic centring**: Incorporates intelligent `fitBounds` viewport padding (`paddingTopLeft: [400, 50]`, `paddingBottomRight: [460, 50]`) that auto-calculates neighborhood shapes into the visible gap between floating panels, avoiding overlap.

### 2. Premium Float & Slide Dashboard UX
*   **Compact Floating Controller**: Merges priority weight sliders and a neighborhood search select dropdown into a single, space-efficient control panel overlaying the top-left map area with glassmorphic backdrop filters.
*   **Spring-Feel Exit Drawer**: Details panels slide out smoothly from the right side of the screen using custom tactile transitions (`cubic-bezier(0.32, 0.72, 0, 1)`) and slide back out-of-view when closed.
*   **Double-Bezel Bento Grid**: Encloses demographic metrics (Population, Income, Rent) in concentric haptic containers alongside safety rate breakdowns and local assets.

### 3. Real-Time Harvesting & Self-Healing Seeder
*   **Toronto CKAN Integration**: Integrates directly with CKAN open data API endpoints to stream spatial boundaries and crime statistics.
*   **English Language Integrity**: Ensures all seeder outputs (AI summaries, metrics, labels) remain strictly in English.
*   **Automated DB Purging**: Features self-healing startup logic that scans records for legacy characters, triggers automated schema migrations, and purges/re-seeds stale data.

### 4. Accessibility Compliant (WCAG 2.1 AA)
*   **Strict Contrast Safe Text**: Darkened muted text styles (`--text-muted`) in both dark and light modes to maintain a contrast ratio greater than `4.5:1` against their respective cards.
*   **Status Color Separation**: Decoupled visual progress bar fills from text labels. Replaced low-contrast status texts with high-contrast text alternatives (`--text-safety`, `--text-transit`, etc.) for maximum legibility in Light Theme.
*   **Tooltip Theme Syncing**: Overrides Leaflet's default tooltip stylesheets (`.leaflet-tooltip`) to synchronize with the app's current Dark/Light theme, correcting white-text-on-white-background legibility bugs.

---

## 🛠️ Tech Stack & Architecture

```mermaid
graph TD
    A[Angular 18 Frontend] -->|HTTP Requests| B[ASP.NET Core Web API]
    B -->|Entity Framework Core| C[(PostgreSQL Database)]
    B -->|CKAN API Integration| D[Toronto Open Data Portal]
    C -->|GeoJSON Polygons & Stats| A
```

*   **Frontend**: Angular 18, Leaflet.js (GIS Polygon Rendering), CSS Custom Variables (Tactile animation easing curves, dynamic theme variables).
*   **Backend**: C# ASP.NET Core Web API (.NET 8), Entity Framework Core (EF Core) with Npgsql driver.
*   **Database**: PostgreSQL 16 (Spatial geometry tables, Crime stats, Amenities).
*   **DevOps**: Docker Compose for containerized database deployment.

---

## 📊 Database Schema Details

The PostgreSQL database comprises three principal entities configured with decimal precision and cascades:

### 1. `Neighborhood` Table
Stores spatial boundaries and summarized demographic/analytical metrics:
*   `Id` (UUID, Primary Key)
*   `Name` (String): The name of the neighborhood.
*   `Number` (Integer): Official Toronto planning area ID.
*   `Population` (Integer): Total demographic size.
*   `AverageIncome` (Decimal): Mean household income.
*   `AverageRent` (Decimal): Mean monthly rental costs.
*   `GeometryJson` (Text): WGS84 GeoJSON coordinate array polygon structure.
*   `AiSummary` (Text): Detailed safety and liveability analysis.
*   `SafetyScore` / `TransitScore` / `EducationScore` / `LifeSkillsScore` (Decimals): Categorical ratings out of 100.
*   `OverallScore` (Decimal): Calculated unweighted baseline rating.

### 2. `CrimeStatistic` Table
Stores granular safety records linked to a parent neighborhood:
*   `Id` (UUID, Primary Key)
*   `NeighborhoodId` (UUID, Foreign Key cascading on delete)
*   `CrimeType` (String): Offence category (e.g., Assault, Auto Theft, Robbery).
*   `RatePer100k` (Decimal): Safety rate normalization.

### 3. `Amenity` Table
Stores local assets within boundaries:
*   `Id` (UUID, Primary Key)
*   `NeighborhoodId` (UUID, Foreign Key cascading on delete)
*   `Name` (String): Name of the asset (e.g. library, school, community park).
*   `Type` (String): Categorization (e.g. `Library`, `CommunityCenter`, `School`, `Park`, `TransitStop`).

---

## 🔌 API Endpoints Reference

### `GET /api/neighborhoods`
Retrieves the list of all neighborhoods, including spatial boundaries for Leaflet overlays.

### `GET /api/neighborhoods/{id}`
Fetches details for a single neighborhood, including related `CrimeStatistics` and `Amenities`.

### `GET /api/neighborhoods/ranking`
Calculates dynamic liveability scores based on user priority weights.
*   **Parameters**:
    *   `safetyWeight` (float, default 0.25)
    *   `transitWeight` (float, default 0.25)
    *   `educationWeight` (float, default 0.25)
    *   `lifeSkillsWeight` (float, default 0.25)
*   **Formula**:
    $$\text{Score} = (\text{Safety} \times W_s) + (\text{Transit} \times W_t) + (\text{Education} \times W_e) + (\text{Life Skills} \times W_l)$$

---

## 🚀 Setup & Launch Guide

### Prerequisites
*   Docker Desktop
*   .NET 8 SDK
*   Node.js (v22.9.0+)

### Step 1: Spin up PostgreSQL
Navigate to the root directory containing `docker-compose.yml` and run:
```bash
docker compose up -d
```
*Creates a Postgres database instance running on `localhost:5432`.*

### Step 2: Start the Web API
In a new terminal, navigate to the `backend` folder and start the ASP.NET Core server:
```bash
cd backend
dotnet run
```
*   The API service starts on **`http://localhost:5092`**.
*   On boot, Entity Framework Core automatically creates tables, verifies database integrity, and triggers CKAN data seeding.
*   Access the Interactive Swagger UI at: `http://localhost:5092/swagger`.

### Step 3: Run the Angular Frontend
In another terminal, navigate to the `frontend` folder and launch the Angular development server:
```bash
cd frontend
npm install
npm start
```
*   The web dashboard opens automatically on **`http://localhost:4200`**.
*   Supports live theme toggling, dynamic priorities rendering, and smooth drawer animations.
