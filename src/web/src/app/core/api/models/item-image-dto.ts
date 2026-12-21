/**
 * One stored image of a closet item.
 */
export interface ItemImageDto {
  id: string;
  role: string;
  url: string;
  width: number | null;
  height: number | null;
}
