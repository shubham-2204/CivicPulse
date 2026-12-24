import type { ComplaintPriority, ComplaintStatus } from '../../core/contracts/domain';

export interface CivicMapMarker {
  id: number;
  lat: number;
  lon: number;
  title: string;
  priority: ComplaintPriority;
  status: ComplaintStatus;
  mine: boolean;
  accessibleName: string;
}
