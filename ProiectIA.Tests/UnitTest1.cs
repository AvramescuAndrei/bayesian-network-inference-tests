using System;
using System.Collections.Generic;
using Xunit; // Asigura-te ca ai xUnit instalat
using Proiect_IA.Core;
using Project_IA.Inference;
using Proiect_IA.IO;

namespace ProiectIA.Tests
{
    public class BayesianNetworkTests
    {
        // Test 1: Verificam ca suma probabilitatilor este 1 (Validare de baza)
        [Fact]
        public void Test_Distributie_SumaEsteUnu()
        {
            // Setup
            var network = new BayesianNetwork();
            var node = new Node("TestNode");
            node.Values = new List<string> { "A", "B", "C" };
            // Adaugam o distributie simpla
            node.CPT[""] = new Dictionary<string, double> { { "A", 0.2 }, { "B", 0.5 }, { "C", 0.3 } };
            network.AddNode(node);

            var inference = new EnumerationInference();
            var evidence = new Evidence();

            // Action
            var result = inference.EnumerationAsk("TestNode", evidence, network);

            double sum = result["A"] + result["B"] + result["C"];
            Assert.Equal(1.0, sum, 3); // Verificam cu precizie de 3 zecimale
        }

        // Test 2: Verificam scenariul "Nota" fara evidente
        // Documentatia zice: P(Nota=MICA) = 0.280, P(Nota=MEDIE) = 0.346, P(Nota=MARE) = 0.374
        [Fact]
        public void Test_ScenariuStudent_FaraEvidente()
        {
            var network = ConstruireReteaStudent();
            var inference = new EnumerationInference();
            var evidence = new Evidence();

            var result = inference.EnumerationAsk("Nota", evidence, network);

            Assert.Equal(0.280, result["MICA"], 2);
            Assert.Equal(0.346, result["MEDIE"], 2);
            Assert.Equal(0.374, result["MARE"], 2);
        }

        // Test 3: Verificam Diagnosticarea
        // Setam Nota=MICA si intrebam daca a studiat
        // Documentatia zice: P(Studiaza=NU) = 0.657
        [Fact]
        public void Test_ScenariuDiagnostic_NotaMica()
        {
            // Setup
            var network = ConstruireReteaStudent();
            var inference = new EnumerationInference();
            var evidence = new Evidence();

            // Setam evidenta: Studentul are nota mica
            evidence.Set("Nota", "MICA");

            // Action
            var result = inference.EnumerationAsk("Studiaza", evidence, network);

            Assert.Equal(0.657, result["NU"], 3);
        }

        // Test 4: Lant Cauzal (A -> B -> C)
        // Verificam daca informatia se propaga prin noduri intermediare
        [Fact]
        public void Test_LantCauzal_PloaieAlunecos()
        {
            // 1. Construim reteaua: Ploaie -> Ud -> Alunecos
            var net = new BayesianNetwork();

            var ploaie = new Node("Ploaie") { Values = { "DA", "NU" } };
            ploaie.CPT[""] = new Dictionary<string, double> { { "DA", 0.2 }, { "NU", 0.8 } };

            var ud = new Node("Ud") { Values = { "DA", "NU" } };
            ud.Parents.Add(ploaie);
            ud.CPT["Ploaie=DA"] = new Dictionary<string, double> { { "DA", 0.9 }, { "NU", 0.1 } }; // Daca ploua, e ud
            ud.CPT["Ploaie=NU"] = new Dictionary<string, double> { { "DA", 0.1 }, { "NU", 0.9 } }; // Daca nu ploua, e uscat

            var alunecos = new Node("Alunecos") { Values = { "DA", "NU" } };
            alunecos.Parents.Add(ud);
            alunecos.CPT["Ud=DA"] = new Dictionary<string, double> { { "DA", 0.7 }, { "NU", 0.3 } }; // Daca e ud, aluneca
            alunecos.CPT["Ud=NU"] = new Dictionary<string, double> { { "DA", 0.0 }, { "NU", 1.0 } }; // Daca e uscat, nu aluneca

            net.AddNode(ploaie);
            net.AddNode(ud);
            net.AddNode(alunecos);

            var inference = new EnumerationInference();

            // 2. Cazul 1: Nu stim nimic despre Ploaie. Cat de probabil e sa fie Alunecos?
            var resultBase = inference.EnumerationAsk("Alunecos", new Evidence(), net);
            double probAlunecosBase = resultBase["DA"];

            // 3. Cazul 2: Stim sigur ca PLOUA.
            var evidence = new Evidence();
            evidence.Set("Ploaie", "DA");
            var resultRain = inference.EnumerationAsk("Alunecos", evidence, net);
            double probAlunecosRain = resultRain["DA"];

            // Assert: Probabilitatea sa fie alunecos trebuie sa fie MAI MARE cand ploua
            // (0.63 vs aprox 0.18)
            Assert.True(probAlunecosRain > probAlunecosBase);
            Assert.Equal(0.63, probAlunecosRain, 2); // Valoare exacta calculata matematic
        }

        // Testam rationamentul complex: Hot -> Alarma <- Cutremur
        [Fact]
        public void Test_ExplainingAway_HotCutremur()
        {
            // 1. Construim reteaua
            var net = new BayesianNetwork();

            var hot = new Node("Hot") { Values = { "T", "F" } }; // True/False
            hot.CPT[""] = new Dictionary<string, double> { { "T", 0.01 }, { "F", 0.99 } }; // Hotii sunt rari

            var cutremur = new Node("Cutremur") { Values = { "T", "F" } };
            cutremur.CPT[""] = new Dictionary<string, double> { { "T", 0.02 }, { "F", 0.98 } }; // Cutremurele sunt rare

            var alarma = new Node("Alarma") { Values = { "T", "F" } };
            alarma.Parents.Add(hot);
            alarma.Parents.Add(cutremur);

            // Setam probabilitatile alarmei
            alarma.CPT["Hot=T,Cutremur=T"] = new Dictionary<string, double> { { "T", 0.95 }, { "F", 0.05 } };
            alarma.CPT["Hot=T,Cutremur=F"] = new Dictionary<string, double> { { "T", 0.94 }, { "F", 0.06 } };
            alarma.CPT["Hot=F,Cutremur=T"] = new Dictionary<string, double> { { "T", 0.29 }, { "F", 0.71 } };
            alarma.CPT["Hot=F,Cutremur=F"] = new Dictionary<string, double> { { "T", 0.001 }, { "F", 0.999 } };

            net.AddNode(hot);
            net.AddNode(cutremur);
            net.AddNode(alarma);

            var inference = new EnumerationInference();

            // Pasul A: Suna Alarma. E hot?
            var ev1 = new Evidence();
            ev1.Set("Alarma", "T");
            var res1 = inference.EnumerationAsk("Hot", ev1, net);
            double probHot_DoarAlarma = res1["T"];

            // Pasul B: Suna Alarma DAR stim ca e Cutremur. E hot?
            var ev2 = new Evidence();
            ev2.Set("Alarma", "T");
            ev2.Set("Cutremur", "T");
            var res2 = inference.EnumerationAsk("Hot", ev2, net);
            double probHot_SiCutremur = res2["T"];

            // Assert: Daca stim de Cutremur, probabilitatea de Hot trebuie sa scada drastic
            // Explicatie: Cutremurul explica alarma, deci ipoteza hotului devine mai putin necesara
            Assert.True(probHot_DoarAlarma > probHot_SiCutremur);
        }

        private BayesianNetwork ConstruireReteaStudent()
        {
            var net = new BayesianNetwork();

            var s = new Node("Studiaza") { Values = { "DA", "NU" } };
            s.CPT[""] = new Dictionary<string, double> { { "DA", 0.6 }, { "NU", 0.4 } };

            var d = new Node("Dificultate") { Values = { "USOARA", "GREA" } };
            d.CPT[""] = new Dictionary<string, double> { { "USOARA", 0.7 }, { "GREA", 0.3 } };

            var n = new Node("Nota") { Values = { "MICA", "MEDIE", "MARE" } };
            n.Parents.Add(s);
            n.Parents.Add(d);

            n.CPT["Studiaza=DA,Dificultate=USOARA"] = new Dictionary<string, double> { { "MICA", 0.1 }, { "MEDIE", 0.3 }, { "MARE", 0.6 } };
            n.CPT["Studiaza=DA,Dificultate=GREA"] = new Dictionary<string, double> { { "MICA", 0.3 }, { "MEDIE", 0.4 }, { "MARE", 0.3 } };
            n.CPT["Studiaza=NU,Dificultate=USOARA"] = new Dictionary<string, double> { { "MICA", 0.4 }, { "MEDIE", 0.4 }, { "MARE", 0.2 } };
            n.CPT["Studiaza=NU,Dificultate=GREA"] = new Dictionary<string, double> { { "MICA", 0.6 }, { "MEDIE", 0.3 }, { "MARE", 0.1 } };

            net.AddNode(s);
            net.AddNode(d);
            net.AddNode(n);

            return net;
        }
    }
}