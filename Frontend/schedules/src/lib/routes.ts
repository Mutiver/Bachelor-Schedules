import { Routes } from "@angular/router";

export const routes: Routes = [
  {
    path: "overview",
    loadComponent: () => import("./components/overview/overview.component").then((m) => m.OverviewComponent)
  }
];
