import { FlowType, JobDTO, SchedulesAPIClientService } from "@affinity-it/api-clients";
import { AjourDialogService, LoadingSpinnerComponent } from "@affinity-it/components-ng";
import { FlowsTypeOverviewComponent } from "@affinity-it/shared";
import { ExtendedPaginatedTableComponent, TableButton, TableColumn } from "@affinity-it/tables";
import { Component, DestroyRef, inject, Signal, ViewChild } from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { MatButtonModule } from "@angular/material/button";
import { MatDialog } from "@angular/material/dialog";
import { MatFormField, MatLabel } from "@angular/material/form-field";
import { MatIcon, MatIconModule } from "@angular/material/icon";
import { MatInput } from "@angular/material/input";
import { MatPaginator } from "@angular/material/paginator";
import { MatSnackBar } from "@angular/material/snack-bar";
import { MatTableModule } from "@angular/material/table";
import { MatTabsModule } from "@angular/material/tabs";
import { Router } from "@angular/router";
import { TranslatePipe, TranslateService } from "@ngx-translate/core";
import { filter, switchMap, tap } from "rxjs";
import { SchedulesDataSource } from "../../data-sources/schedules-data-source";
import { DetailsComponent } from "../details/details.component";

@Component({
  selector: "schedules-overview",
  imports: [
    MatPaginator,
    MatTableModule,
    MatFormField,
    MatLabel,
    MatInput,
    LoadingSpinnerComponent,
    MatIcon,
    MatButtonModule,
    MatTabsModule,
    MatIconModule,
    ExtendedPaginatedTableComponent,
    FlowsTypeOverviewComponent,
    TranslatePipe
  ],
  templateUrl: "./overview.component.html",
  styleUrl: "./overview.component.scss",
  providers: [SchedulesDataSource]
})
export class OverviewComponent {
  @ViewChild(ExtendedPaginatedTableComponent)
  private extendedPaginatedTableComponent!: ExtendedPaginatedTableComponent<JobDTO>;

  private readonly schedulesDataSource = inject(SchedulesDataSource);
  private readonly schedulesAPIClientService = inject(SchedulesAPIClientService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly dialogService = inject(AjourDialogService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly translateService = inject(TranslateService);

  public flowTypes = FlowType;
  public url = "/admin/schedules/overview";

  public get dataSource(): SchedulesDataSource {
    return this.schedulesDataSource;
  }

  public get columns(): TableColumn<JobDTO>[] {
    return [
      {
        columnDef: "id",
        headerTranslationKey: "tables.id",
        cell: (element: JobDTO) => element.id.toString(),
        canCopy: true
      },
      {
        columnDef: "name",
        headerTranslationKey: "tables.name",
        cell: (element: JobDTO) => element.name,
        canCopy: false
      },
      {
        columnDef: "logStatus",
        headerTranslationKey: "tables.logStatus",
        cell: (element: JobDTO) => element.logStatus.toString(),
        canCopy: false
      },
      {
        columnDef: "lastExecutedAt",
        headerTranslationKey: "tables.lastExecutedAt",
        cell: (element: JobDTO) => new Date(element.lastExecutedAt).toLocaleString(),
        canCopy: false
      }
    ];
  }

  public get buttons(): TableButton<JobDTO>[] {
    return [
      {
        icon: "edit",
        action: (element: any) => this.inspectSchedule(element.id)
      },
      {
        icon: "delete",
        action: (element: any) => this.deleteSchedule(element.id)
      }
    ]
  }

  public inspectSchedule(scheduleId: string): void {
    this.dialog.open(DetailsComponent, {
      data: { scheduleId: scheduleId }
    });
  }

  public deleteSchedule(scheduleId: string): void {
    if (scheduleId) {
      this.dialogService
        .openConfirmDialog(
          "schedules.delete.title",
          "schedules.delete.confirmation",
          "schedules.delete.displayName",
          "general.cancel"
        )
        .pipe(
          filter((shouldDelete) => shouldDelete),
          switchMap(() => this.schedulesAPIClientService.deleteSchedule(scheduleId)),
          tap({
            next: () => {
              this.showSnackbar("schedules.delete.success");
              this.loadDataEntries(1, 10);
            },
            error: () => {
              this.showSnackbar("schedules.delete.error");
            }
          }),
          takeUntilDestroyed(this.destroyRef)
        )
        .subscribe();
    }
  }

  private showSnackbar(messageKey: string): void {
    this.snackBar.open(this.translateService.instant(messageKey), undefined, { duration: 6000 });
  }

  public get isLoading$(): Signal<boolean> {
    return this.dataSource.$loading;
  }

  public didClickCreateSchedule(): void {
    void this.router.navigate([`/admin/flows/schedules/create`], { queryParams: { url: this.url } });
  }

  private loadDataEntries(page: number, pageSize: number): void {
    this.extendedPaginatedTableComponent.loadDataEntries(page, pageSize);
  }
}
