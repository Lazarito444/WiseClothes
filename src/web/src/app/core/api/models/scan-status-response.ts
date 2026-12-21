import { ClosetItemDto } from './closet-item-dto';
/**
 * Scan polling response.
 */
export interface ScanStatusResponse {
  scanJobId: string;
  status: string;
  errorCode: string | null;
  item: ClosetItemDto | null;
}
