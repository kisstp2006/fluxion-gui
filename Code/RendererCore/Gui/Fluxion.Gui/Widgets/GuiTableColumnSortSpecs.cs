// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>How a table is sorted by one column, see <see cref="GuiTableSortSpecs"/>.</summary>
/// <param name="ColumnUserID">The user id of the column from <see cref="Gui.TableSetupColumn"/>.</param>
/// <param name="ColumnIndex">The index of the column.</param>
/// <param name="SortOrder">0 for the primary sort column, 1 for the next one and so on.</param>
/// <param name="SortDirection">The direction.</param>
public readonly record struct GuiTableColumnSortSpecs(uint ColumnUserID, int ColumnIndex, int SortOrder, GuiSortDirection SortDirection);
