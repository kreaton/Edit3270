/* REXX - SALES REPORT                                               */
/* Prints the sales, sorted by region, with a total for each one.    */
/* Runs under TSO/E, z/VM, ooRexx and Regina.                        */

/* region/item/quantity/price, sorted by region */
sale.1 = 'EAST/SANDPAPER/200/1.25'
sale.2 = 'EAST/SCREWDRIVER/15/7.50'
sale.3 = 'NORTH/HAMMER/5/19.95'
sale.4 = 'NORTH/SCREWDRIVER/40/7.50'
sale.5 = 'SOUTH/HAMMER/12/19.95'
sale.6 = 'SOUTH/PAINT 5 L/3/289.00'
sale.7 = 'WEST/PAINT 5 L/7/289.00'
sale.8 = 'WEST/WOOD GLUE/24/45.50'
sale.0 = 8

last_region  = ''
region_total = 0
grand_total  = 0

say left('REGION', 12)left('ITEM', 22)'QUANTITY'right('AMOUNT', 16)
do i = 1 to sale.0
  parse var sale.i region '/' item '/' quantity '/' price
  if region \= last_region then do
    if last_region \= '' then
      call print_total 'TOTAL', last_region, region_total
    last_region  = region
    region_total = 0
  end
  amount       = quantity * price
  region_total = region_total + amount
  grand_total  = grand_total + amount
  say left(region, 12)left(item, 22)right(quantity, 6) ||,
      format(amount, 15, 2)
  /* say 'DEBUG:' item amount */
end
call print_total 'TOTAL', last_region, region_total
call print_total 'GRAND TOTAL', '', grand_total
exit 0

print_total: procedure
  parse arg text, region, total
  say left(text, 12)left(region, 32)format(total, 11, 2)
  return
