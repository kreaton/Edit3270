import java.math.BigDecimal;
import java.util.List;
import java.util.Locale;

/**
 * SALES REPORT
 * Prints the sales, sorted by region, with a total for each one.
 * Run it with: java SalesReport.java
 */
public class SalesReport {

    record Sale(String region, String item, int quantity, BigDecimal price) {
        BigDecimal amount() {
            return price.multiply(BigDecimal.valueOf(quantity));
        }
    }

    // Sorted by region, as the report needs them
    static final List<Sale> SALES = List.of(
        sale("EAST",  "SANDPAPER",   200, "1.25"),
        sale("EAST",  "SCREWDRIVER",  15, "7.50"),
        sale("NORTH", "HAMMER",        5, "19.95"),
        sale("NORTH", "SCREWDRIVER",  40, "7.50"),
        sale("SOUTH", "HAMMER",       12, "19.95"),
        sale("SOUTH", "PAINT 5 L",     3, "289.00"),
        sale("WEST",  "PAINT 5 L",     7, "289.00"),
        sale("WEST",  "WOOD GLUE",    24, "45.50"));

    static Sale sale(String region, String item, int quantity, String price) {
        return new Sale(region, item, quantity, new BigDecimal(price));
    }

    static void print(String format, Object... values) {
        System.out.println(String.format(Locale.ROOT, format, values));
    }

    static void printTotal(String text, String region, BigDecimal total) {
        print("%-12s%-32s%,14.2f", text, region, total);
    }

    public static void main(String[] args) {
        BigDecimal regionTotal = BigDecimal.ZERO;
        BigDecimal grandTotal = BigDecimal.ZERO;
        String lastRegion = "";

        print("%-12s%-22s%8s%16s", "REGION", "ITEM", "QUANTITY", "AMOUNT");
        for (Sale s : SALES) {
            if (!s.region().equals(lastRegion)) {
                if (!lastRegion.isEmpty()) {
                    printTotal("TOTAL", lastRegion, regionTotal);
                }
                lastRegion = s.region();
                regionTotal = BigDecimal.ZERO;
            }
            regionTotal = regionTotal.add(s.amount());
            grandTotal = grandTotal.add(s.amount());
            print("%-12s%-22s%,6d%18s", s.region(), s.item(), s.quantity(),
                String.format(Locale.ROOT, "%,.2f", s.amount()));
            // System.out.println("DEBUG: " + s);
        }
        printTotal("TOTAL", lastRegion, regionTotal);
        printTotal("GRAND TOTAL", "", grandTotal);
    }
}
