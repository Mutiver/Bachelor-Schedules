import { JobDTO, SchedulesAPIClientService } from "@affinity-it/api-clients";
import { BaseDataSource } from "@affinity-it/tables";
import { DestroyRef, inject, Injectable } from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";

@Injectable({
  providedIn: "root"
})
export class SchedulesDataSource extends BaseDataSource<JobDTO> {
  private readonly schedulesAPIClientService = inject(SchedulesAPIClientService);
  private readonly destroyRef = inject(DestroyRef);

  public loadEntries(page: number, pageSize: number, searchQuery: string | null): void {
    this.loading = true;
    this.schedulesAPIClientService
      .getSchedules(page, pageSize, searchQuery)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((data) => {
        this.loading = false;
        this.entries$.next(data.data);
        this.latestPage = data;
      });
  }
}