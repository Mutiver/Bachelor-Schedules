export interface CreateJobDTO {
  name: string;
  schedule: string;
  data: unknown;
  repeats: number | null;
  ttl: Date | null; // Time To Live, a date when the schedule will expire
}
