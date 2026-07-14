# Oracle data and aggregator formatting

## Production reality

- Source is a **view** (not necessarily a base table)
- The view/query runs **for each site**
- Columns available for the file:

| Column | Purpose |
|--------|---------|
| `Fill_stn_id` | Site id |
| `Fill_Stn_name` | Site name |
| `pos_Srl` | Product / POS serial |
| `pos_Descr` | Description |
| `stock_units` | Stock units |
| `bar_code` | Barcode |
| `plu_price` | Price |

## Learning / POC approach

- **This POC:** Oracle XE 21 in Docker (`localhost:1521`, PDB **XEPDB1**)
- Schema/user: `PRICE_EXPORT` (see `database/002_*.sql` and `003_*.sql`)
- Table `price_export_rows` has the **same columns** as the production view contract
- Read with **Dapper** + Oracle managed driver (Phase 2)
- Service thinks: “get rows for site X” (`WHERE fill_stn_id = :siteId`)
- Phase 6: replace `FROM price_export_rows` with the real view name (same columns)

### Where to create objects in Database Client

Connection: **XEPDB1** @ `localhost:1521` (your screenshot — correct PDB).

1. Expand **Schemas** (not Global metadata / Storage).
2. Run `002_oracle_xe_create_user.sql` as **SYSTEM** (or a DBA user) on XEPDB1.
3. Refresh Schemas → you should see **PRICE_EXPORT**.
4. Open a SQL query **as PRICE_EXPORT** (or set current schema) and run `003_oracle_xe_table_and_seed.sql`.
5. Confirm: **Schemas → PRICE_EXPORT → Tables → PRICE_EXPORT_ROWS**.

Do **not** create the learning table under **SYS**.

## Aggregator massaging

Each aggregator gets mostly the same data, but before CSV generation we may:

- Rename headers
- Include / exclude columns
- Add extra derived columns
- Change formats (decimals, encoding, etc.)

That logic belongs in **formatter / mapper** classes (or config), not in the SQL view if we can help it — so one view serves many aggregators.

### Talabat (from existing project DTO)

Target shape (all strings in the DTO today):

| Field | Notes |
|-------|--------|
| `sku` | **POC:** `pos_Srl` (`PriceRow.PosSrl`) |
| `barcode` | **POC:** `bar_code` (`PriceRow.BarCode`) |
| `price` | **POC:** `plu_price` as invariant string (`PriceRow.PluPrice`) |
| `active` | **POC:** `"1"` if `stock_units > 0`, else `"0"` (adjust when real rule known) |

```csharp
public class TalabatPriceInfoDto
{
    public string sku { get; set; }
    public string barcode { get; set; }
    public string price { get; set; }
    public string active { get; set; }
}
```

### Instashop (from existing AutoMapper)

```csharp
CreateMap<CstoreStockActivityInfo, InstaShopPriceInfoDto>()
     .ForMember(d => d.SiteNo, s => s.MapFrom(s => s.FILL_STN_ID))
     .ForMember(d => d.InternalPLU, s => s.MapFrom(s => s.POS_SRL))
     .ForMember(d => d.InternationalBarcode, s => s.MapFrom(s => s.BAR_CODE))
     .ForMember(d => d.ProductDescription, s => s.MapFrom(s => s.POS_DESCR))
     .ForMember(d => d.RSP, s => s.MapFrom(s => s.PLU_PRICE))
     .ForMember(d => d.StockIndicator, s => s.MapFrom(s => s.IS_ACTIVE));
```

| Instashop field | Source (legacy) | Our `PriceRow` / POC |
|-----------------|-----------------|----------------------|
| `SiteNo` | `FILL_STN_ID` | `FillStnId` |
| `InternalPLU` | `POS_SRL` | `PosSrl` |
| `InternationalBarcode` | `BAR_CODE` | `BarCode` |
| `ProductDescription` | `POS_DESCR` | `PosDescr` |
| `RSP` | `PLU_PRICE` | `PluPrice` (invariant string) |
| `OriginalPrice` | *(not in this CreateMap)* | **POC:** empty string until real rule known |
| `StockIndicator` | `IS_ACTIVE` | **POC:** no `IS_ACTIVE` on sim table — use `"1"` if `StockUnits > 0` else `"0"` (same idea as Talabat `active`) |

CSV header order (all strings):  
`SiteNo,InternalPLU,InternationalBarcode,ProductDescription,RSP,OriginalPrice,StockIndicator`

## Open points (fill later)

- Exact site filter parameter name on the real view
- **Talabat:** confirm `sku` and `active` mapping from `PriceRow`
- **Instashop:** mapping recorded (see above); `OriginalPrice` + real `IS_ACTIVE` still open if prod differs from POC
- CSV delimiter, header casing, and file naming per aggregator
