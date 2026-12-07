// A file picked one by one or within a folder, by its path in that folder when it has one.
export function pathOf(file: File): string {
  return file.webkitRelativePath || file.name;
}
